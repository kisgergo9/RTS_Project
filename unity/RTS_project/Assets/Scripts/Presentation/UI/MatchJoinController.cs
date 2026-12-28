using System.Collections.Generic;
using System.Net.Sockets;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// A csatlakozási képernyő: a hálózaton talált lobbyk, a host IP-címe, Csatlakozás és Vissza gomb.
[DisallowMultipleComponent]
public sealed class MatchJoinController : MonoBehaviour
{
    [Header("LAN-felderítés")]
    [Tooltip("Ide kerülnek a talált lobbyk gombjai.")]
    [SerializeField]
    private RectTransform lanLobbyList;

    [Tooltip("Inaktív mintagomb, ebből készül a lobbyk gombja.")]
    [SerializeField]
    private Button lanLobbyTemplate;

    [SerializeField]
    private TMP_Text lanStatusText;

    [Tooltip("Ennyi ideig \"Keresés…\" a felirat, utána \"Nincs nyitott lobby\".")]
    [SerializeField, Min(0f)]
    private float searchingSeconds = 2f;

    [Header("Kézi csatlakozás")]
    [SerializeField]
    private TMP_InputField addressInput;

    [SerializeField]
    private Button connectButton;

    [SerializeField]
    private Button backButton;

    [SerializeField]
    private TMP_Text statusText;

    [SerializeField]
    private string defaultAddress = "127.0.0.1";

    [Tooltip("A Vissza gombbal betöltött jelenet.")]
    [SerializeField]
    private string mainMenuSceneName = "MainMenu";

    private bool _connecting;
    private LanDiscoveryBrowser _browser;
    private float _searchStarted;
    private readonly List<Button> _lobbyButtons = new List<Button>();

    private void Awake()
    {
        if (addressInput != null && string.IsNullOrWhiteSpace(addressInput.text))
            addressInput.text = defaultAddress;

        string reason = NetworkSession.LastDisconnectReason;
        NetworkSession.LastDisconnectReason = null;
        SetStatus(string.IsNullOrEmpty(reason) ? string.Empty : reason);
    }

    private void OnEnable()
    {
        if (connectButton != null)
            connectButton.onClick.AddListener(OnConnectClicked);

        if (backButton != null)
            backButton.onClick.AddListener(OnBackClicked);

        StartBrowsing();
    }

    private void OnDisable()
    {
        if (connectButton != null)
            connectButton.onClick.RemoveListener(OnConnectClicked);

        if (backButton != null)
            backButton.onClick.RemoveListener(OnBackClicked);

        StopListening();
        StopBrowsing();
    }

    private void Update()
    {
        if (_browser == null)
            return;

        if (_browser.Poll(Time.realtimeSinceStartup))
            RebuildLobbyList();

        if (_browser.Lobbies.Count == 0)
        {
            SetLanStatus(Time.realtimeSinceStartup - _searchStarted < searchingSeconds
                ? "Keresés…"
                : "Nincs nyitott lobby a hálózaton.");
        }
    }

    // A lobby gombja: a címet beírja a mezőbe, és csatlakozik.
    public void JoinLanLobby(LanLobby lobby)
    {
        if (lobby == null || lobby.Info.IsFull || _connecting)
            return;

        if (addressInput != null)
        {
            addressInput.text = lobby.Info.Port == NetworkSession.DefaultPort
                ? lobby.Address
                : $"{lobby.Address}:{lobby.Info.Port}";
        }

        OnConnectClicked();
    }

    public static string FormatLobby(LanLobby lobby)
    {
        LanLobbyInfo info = lobby.Info;
        string name = string.IsNullOrWhiteSpace(info.HostName) ? "Ismeretlen host" : info.HostName;
        string state = info.IsFull ? "megtelt" : $"{info.OccupiedSlots}/{info.SlotCount} játékos";
        return $"{name} lobbyja – {state} – {lobby.Address}";
    }

    private void StartBrowsing()
    {
        StopBrowsing();

        try
        {
            _browser = new LanDiscoveryBrowser();
        }
        catch (SocketException exception)
        {
            Debug.LogWarning($"A LAN-felderítés nem indult el: {exception.Message}", this);
            SetLanStatus("A hálózati keresés nem érhető el, add meg a host IP-címét.");
            return;
        }

        _searchStarted = Time.realtimeSinceStartup;
        RebuildLobbyList();
    }

    private void StopBrowsing()
    {
        _browser?.Dispose();
        _browser = null;
    }

    private void RebuildLobbyList()
    {
        foreach (Button button in _lobbyButtons)
        {
            if (button != null)
                Destroy(button.gameObject);
        }

        _lobbyButtons.Clear();

        if (_browser == null || lanLobbyList == null || lanLobbyTemplate == null)
            return;

        foreach (LanLobby lobby in _browser.Lobbies)
        {
            Button button = Instantiate(lanLobbyTemplate, lanLobbyList);
            button.gameObject.SetActive(true);
            button.interactable = !lobby.Info.IsFull && !_connecting;
            button.GetComponentInChildren<TMP_Text>().text = FormatLobby(lobby);

            LanLobby target = lobby;
            button.onClick.AddListener(() => JoinLanLobby(target));
            _lobbyButtons.Add(button);
        }

        SetLanStatus(_browser.Lobbies.Count > 0 ? string.Empty : "Keresés…");

        if (lanStatusText != null)
            lanStatusText.gameObject.SetActive(_browser.Lobbies.Count == 0);
    }

    private void SetLanStatus(string message)
    {
        if (lanStatusText != null)
            lanStatusText.text = message;
    }

    public void OnConnectClicked()
    {
        if (_connecting)
            return;

        if (!TryParseAddress(addressInput != null ? addressInput.text : defaultAddress,
                out string host, out ushort port))
        {
            SetStatus("Érvénytelen cím. Példa: 192.168.0.12 vagy 192.168.0.12:7777");
            return;
        }

        NetworkSession.Shutdown();

        if (!NetworkSession.StartClient(host, port))
        {
            SetStatus("A csatlakozás nem indítható el.");
            return;
        }

        _connecting = true;
        NetworkSession.Lobby.Disconnected += OnDisconnected;

        if (connectButton != null)
            connectButton.interactable = false;

        RebuildLobbyList();

        SetStatus($"Csatlakozás: {host}:{port}…");
    }

    public void OnBackClicked()
    {
        StopListening();
        NetworkSession.Shutdown();

        if (Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
            SceneManager.LoadScene(mainMenuSceneName);
        else
            Debug.LogError($"A(z) '{mainMenuSceneName}' jelenet nincs a Build Settings listájában.", this);
    }

    // „cím” vagy „cím:port” alakú bemenet feldolgozása.
    public static bool TryParseAddress(string input, out string host, out ushort port)
    {
        host = null;
        port = NetworkSession.DefaultPort;

        if (string.IsNullOrWhiteSpace(input))
            return false;

        string trimmed = input.Trim();
        int colon = trimmed.LastIndexOf(':');

        if (colon >= 0)
        {
            if (!ushort.TryParse(trimmed.Substring(colon + 1), out port) || port == 0)
                return false;

            trimmed = trimmed.Substring(0, colon);
        }

        if (trimmed.Length == 0 || trimmed.Contains(" "))
            return false;

        host = trimmed;
        return true;
    }

    private void OnDisconnected(string reason)
    {
        StopListening();
        NetworkSession.Shutdown();

        if (connectButton != null)
            connectButton.interactable = true;

        RebuildLobbyList();

        SetStatus(reason == LobbyNetwork.ConnectionLostReason
            ? "Nem sikerült csatlakozni. Ellenőrizd a címet, és hogy a host lobbyja nyitva van-e."
            : reason);
    }

    private void StopListening()
    {
        if (!_connecting)
            return;

        _connecting = false;

        if (NetworkSession.Lobby != null)
            NetworkSession.Lobby.Disconnected -= OnDisconnected;
    }

    private void SetStatus(string message)
    {
        if (statusText != null)
            statusText.text = message;
    }
}
