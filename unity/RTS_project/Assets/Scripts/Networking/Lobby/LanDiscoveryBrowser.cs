using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

// Egy megtalált lobby: a host címe és a válaszában kapott adatok.
public sealed class LanLobby
{
    public LanLobby(string address, LanLobbyInfo info, float lastSeen)
    {
        Address = address;
        Info = info;
        LastSeen = lastSeen;
    }

    public string Address { get; internal set; }
    public LanLobbyInfo Info { get; internal set; }
    public float LastSeen { get; internal set; }

    public override string ToString()
    {
        return $"{Info.HostName} ({Info.OccupiedSlots}/{Info.SlotCount}) @ {Address}:{Info.Port}";
    }
}

// A kliens oldala: rendszeresen rákérdez a hálózaton a nyitott lobbykra, és gyűjti a válaszokat.
public sealed class LanDiscoveryBrowser : IDisposable
{
    private readonly UdpClient _socket;
    private readonly List<IPEndPoint> _targets;
    private readonly Dictionary<int, LanLobby> _lobbies = new Dictionary<int, LanLobby>();
    private readonly List<LanLobby> _sorted = new List<LanLobby>();
    private readonly byte[] _request = LanDiscoveryMessage.CreateRequest();
    private float _nextQuery = float.NegativeInfinity;

    // targets: tesztekhez; alapból a broadcast címek és a saját gép.
    public LanDiscoveryBrowser(int port = LanDiscovery.DefaultPort, IEnumerable<IPAddress> targets = null)
    {
        _socket = new UdpClient(new IPEndPoint(IPAddress.Any, 0)) { EnableBroadcast = true };
        LanDiscoverySockets.IgnoreConnectionReset(_socket);

        _targets = new List<IPEndPoint>();

        foreach (IPAddress address in targets ?? GetDefaultTargets())
            _targets.Add(new IPEndPoint(address, port));
    }

    // A megtalált lobbyk, név és cím szerint rendezve.
    public IReadOnlyList<LanLobby> Lobbies => _sorted;

    // Kérdez (ha esedékes), feldolgozza a válaszokat, és törli az elnémult lobbykat.
    // Igaz, ha a lista megváltozott.
    public bool Poll(float now)
    {
        if (now >= _nextQuery)
        {
            foreach (IPEndPoint target in _targets)
                LanDiscoverySockets.TrySend(_socket, _request, target);

            _nextQuery = now + LanDiscovery.QueryIntervalSeconds;
        }

        bool changed = false;

        while (LanDiscoverySockets.TryReceive(_socket, out byte[] data, out IPEndPoint sender))
        {
            if (LanDiscoveryMessage.TryReadResponse(data, out LanLobbyInfo info))
                changed |= Add(sender.Address, info, now);
        }

        changed |= RemoveExpired(now);

        if (changed)
            Sort();

        return changed;
    }

    public void Dispose()
    {
        _socket.Close();
    }

    private bool Add(IPAddress sender, LanLobbyInfo info, float now)
    {
        string address = sender.ToString();

        if (!_lobbies.TryGetValue(info.SessionId, out LanLobby lobby))
        {
            _lobbies.Add(info.SessionId, new LanLobby(address, info, now));
            return true;
        }

        bool changed = !SameInfo(lobby.Info, info);
        lobby.Info = info;
        lobby.LastSeen = now;

        // Ugyanaz a host több úton is válaszolhat; a hálózati cím jobb, mint a 127.0.0.1.
        if (lobby.Address != address && IPAddress.IsLoopback(IPAddress.Parse(lobby.Address)) &&
            !IPAddress.IsLoopback(sender))
        {
            lobby.Address = address;
            changed = true;
        }

        return changed;
    }

    private bool RemoveExpired(float now)
    {
        List<int> expired = null;

        foreach (KeyValuePair<int, LanLobby> pair in _lobbies)
        {
            if (now - pair.Value.LastSeen > LanDiscovery.LobbyTimeoutSeconds)
                (expired ??= new List<int>()).Add(pair.Key);
        }

        if (expired == null)
            return false;

        foreach (int sessionId in expired)
            _lobbies.Remove(sessionId);

        return true;
    }

    private void Sort()
    {
        _sorted.Clear();
        _sorted.AddRange(_lobbies.Values);
        _sorted.Sort((a, b) =>
        {
            int byName = string.Compare(a.Info.HostName, b.Info.HostName, StringComparison.CurrentCulture);
            return byName != 0 ? byName : string.CompareOrdinal(a.Address, b.Address);
        });
    }

    private static bool SameInfo(LanLobbyInfo a, LanLobbyInfo b)
    {
        return a.HostName == b.HostName && a.Port == b.Port &&
               a.OccupiedSlots == b.OccupiedSlots && a.SlotCount == b.SlotCount;
    }

    // Általános broadcast, az egyes hálózati kártyák saját broadcast címe és a saját gép.
    private static List<IPAddress> GetDefaultTargets()
    {
        List<IPAddress> targets = new List<IPAddress> { IPAddress.Broadcast, IPAddress.Loopback };

        try
        {
            foreach (NetworkInterface adapter in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (adapter.OperationalStatus != OperationalStatus.Up ||
                    adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                    continue;

                foreach (UnicastIPAddressInformation unicast in adapter.GetIPProperties().UnicastAddresses)
                {
                    IPAddress broadcast = GetBroadcastAddress(unicast);

                    if (broadcast != null && !targets.Contains(broadcast))
                        targets.Add(broadcast);
                }
            }
        }
        catch (Exception)
        {
            // Ha a kártyák nem kérdezhetők le, az általános broadcast is elég.
        }

        return targets;
    }

    private static IPAddress GetBroadcastAddress(UnicastIPAddressInformation unicast)
    {
        if (unicast.Address.AddressFamily != AddressFamily.InterNetwork)
            return null;

        IPAddress mask;

        try
        {
            mask = unicast.IPv4Mask;
        }
        catch (Exception)
        {
            return null;
        }

        if (mask == null || mask.Equals(IPAddress.Any))
            return null;

        byte[] address = unicast.Address.GetAddressBytes();
        byte[] maskBytes = mask.GetAddressBytes();

        for (int i = 0; i < address.Length; i++)
            address[i] = (byte)(address[i] | ~maskBytes[i]);

        return new IPAddress(address);
    }
}
