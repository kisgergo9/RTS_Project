using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(BaseController))]
public class BaseTestInput : MonoBehaviour
{
    [SerializeField] private int startingConcrete = 100000;
    [SerializeField] private float testDamage = 40f;

    private readonly Key[] productionKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };
    private readonly Key[] upgradeKeys = { Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8 };

    private BaseController controller;
    private GameBootstrapper bootstrapper;
    private string lastMessage = "";

    // A GameBootstrapper Awake-je ekkorra már inicializálta a bázist.
    private void Start()
    {
        controller = GetComponent<BaseController>();
        bootstrapper = FindFirstObjectByType<GameBootstrapper>();

        // A teszthez a tulajdonos játékos készlete kap betont.
        if (controller.Wallet != null)
        {
            controller.Wallet.Add(ResourceType.Concrete, startingConcrete);
        }
    }

    private void Update()
    {
        if (Keyboard.current == null)
        {
            return;
        }

        HandleCollapseKey();
        HandleDamageKey();
        HandleActionKeys();
    }

    private void HandleCollapseKey()
    {
        if (Keyboard.current[Key.K].wasPressedThisFrame)
        {
            controller.Data.Collapse();
            lastMessage = "A bázis leomlott";
        }
    }

    // Az első még álló tornyot sebzi.
    private void HandleDamageKey()
    {
        if (!Keyboard.current[Key.T].wasPressedThisFrame)
        {
            return;
        }

        BaseData data = controller.Data;

        for (int i = 0; i < data.TurretCount; i++)
        {
            if (data.GetTurret(i).IsAlive)
            {
                data.DamageTurret(i, testDamage);
                lastMessage = $"A(z) {i + 1}. torony sebződött";
                return;
            }
        }
    }

    private void HandleActionKeys()
    {
        for (int i = 0; i < productionKeys.Length; i++)
        {
            if (Keyboard.current[productionKeys[i]].wasPressedThisFrame)
            {
                StartAction(i, BuildingAction.Produce);
            }

            if (Keyboard.current[upgradeKeys[i]].wasPressedThisFrame)
            {
                StartAction(i, BuildingAction.Upgrade);
            }
        }
    }

    private void StartAction(int buildingIndex, BuildingAction action)
    {
        ActionInfo info = controller.StartAction(buildingIndex, action);
        string actionName = action == BuildingAction.Produce ? "termelés" : "fejlesztés";

        lastMessage = $"{BaseController.ResourceNames[buildingIndex]}, {actionName}: {GetInfoText(info)}";
    }

    private void OnGUI()
    {
        IResourceWallet wallet = controller.Wallet;

        if (wallet == null)
        {
            return;
        }

        BaseData data = controller.Data;

        GUILayout.BeginArea(new Rect(10, 10, 420, 250), GUI.skin.box);
        GUILayout.Label(GetStateText());

        for (int i = 0; i < data.BuildingCount; i++)
        {
            GUILayout.Label($"{BaseController.ResourceNames[i]}: {wallet.GetAmount(BaseData.GetResource(i))} | {GetBuildingText(data, i)}");
        }

        GUILayout.Label(GetTurretText(data));
        GUILayout.Label("1-4: termelés, 5-8: fejlesztés, T: torony sebzése, K: leomlás");
        GUILayout.Label(lastMessage);
        GUILayout.EndArea();
    }

    // A tulajdonost a közös állapotból olvassa vissza, így látszik, hogy a bázis be van kötve.
    private string GetStateText()
    {
        GameState state = bootstrapper.State;

        if (!state.World.TryGetBase(controller.Data.BaseId, out BaseData stateBase))
        {
            return "A bázis nincs a State-ben";
        }

        if (stateBase.Owner.Type != BaseOwnerType.Player)
        {
            return "State: gazdátlan bázis";
        }

        return $"State: {state.Players.GetPlayer(stateBase.Owner.PlayerId).PlayerName} bázisa";
    }

    // Az álló tornyok és az életük, pl. "Tornyok: 1:100 2:60".
    private string GetTurretText(BaseData data)
    {
        string text = "Tornyok:";

        for (int i = 0; i < data.TurretCount; i++)
        {
            if (data.GetTurret(i).IsAlive)
            {
                text += $" {i + 1}:{Mathf.CeilToInt(data.GetTurret(i).Health)}";
            }
        }

        return text;
    }

    private string GetBuildingText(BaseData data, int buildingIndex)
    {
        string text = $"{data.GetLevel(buildingIndex)}. szint";

        if (buildingIndex == data.ProducingIndex)
        {
            text += $", termel: {Mathf.Ceil(data.ProductionTimeLeft)} mp";
        }

        if (buildingIndex == data.UpgradingIndex)
        {
            text += $", fejlődik: {Mathf.Ceil(data.UpgradeTimeLeft)} mp";
        }

        return text;
    }

    private string GetInfoText(ActionInfo info)
    {
        switch (info)
        {
            case ActionInfo.Started:
                return "elindult";

            case ActionInfo.ActionRunning:
                return "ilyen művelet már megy a bázison";

            case ActionInfo.MaxLevelReached:
                return "elérte a legmagasabb szintet";

            case ActionInfo.NotEnoughConcrete:
                return "nincs elég beton";

            case ActionInfo.NotAllowed:
                return "csak játékos bázisán indítható";

            default:
                return info.ToString();
        }
    }
}
