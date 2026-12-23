using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class PlayerSetup
{
    public int playerId;
    public string playerName;
}

public sealed class GameBootstrapper : MonoBehaviour
{
    [Header("Players")]

    [SerializeField]
    private PlayerSetup[] players;

    [Header("Bases")]

    [SerializeField]
    private BaseController[] bases;

    [Header("Units")]

    [SerializeField]
    private UnitGroupMember[] units;

    [Header("World Generation (optional)")]

    [Tooltip("Ha meg van adva, a bázisok a generált világból származnak, " +
             "és a Bases tömbnek üresnek kell lennie.")]
    [SerializeField]
    private WorldGenerationSetup worldGeneration;

    [SerializeField]
    private WorldSceneBuilder worldBuilder;

    [Tooltip("IDEIGLENES: a helyi játékos azonosítója, amíg nincs hálózat. " +
             "Az ő bázisai saját (zöld), a többi játékosé ellenséges (piros) zászlót kapnak.")]
    [SerializeField]
    private int localPlayerId;

    // Generált világ esetén a generálás eredménye, egyébként null.
    public WorldLayout WorldLayout { get; private set; }

    // A beállított játékosok azonosítói (szerkesztőben is olvasható).
    public IEnumerable<int> ConfiguredPlayerIds
    {
        get
        {
            if (players == null)
                yield break;

            foreach (PlayerSetup setup in players)
            {
                if (setup != null)
                    yield return setup.playerId;
            }
        }
    }

    [Header("Game Data")]
    [SerializeField]
    private GameObjectDefinition[] gameObjectDefinitions;

    public GameDataRegistry GameData { get; private set; }

    public GameState State { get; private set; }

    private UnitIdAllocator _unitIdAllocator;
    private GameObjectRegistrar _registrar;

    private bool _initialized;

    /// <summary>
    /// Lobbyból indított mérkőzésnél a játékosok és a helyi játékos megadása.
    /// Az inicializálás előtt kell hívni (a GameObject ekkor még inaktív);
    /// a jelenetben beállított Players lista helyett ezek érvényesek.
    /// </summary>
    public void ConfigureMatch(PlayerSetup[] matchPlayers, int matchLocalPlayerId)
    {
        if (_initialized)
            throw new InvalidOperationException(
                "A GameBootstrapper már inicializálva lett.");
		

        players = matchPlayers ?? throw new ArgumentNullException(nameof(matchPlayers));
        localPlayerId = matchLocalPlayerId;
    }

    private void Awake()
    {
		_registrar = GetComponent<GameObjectRegistrar>();

        // A generált világos jelenetekben nincs a GameObjecten, ilyenkor itt jön létre.
        if (_registrar == null)
            _registrar = gameObject.AddComponent<GameObjectRegistrar>();

        Initialize();
    }

	private void InitializeGameData()
    {
        GameData = new GameDataRegistry(gameObjectDefinitions);

        Debug.Log(
            $"GameDataRegistry inicializálva. " +
            $"Objektumdefiníciók száma: {GameData.GameObjectCount}");
    }

    public void Initialize()
    {
        if (_initialized)
        {
            Debug.LogError(
                "A GameBootstrapper már inicializálva lett.",
                this);
            return;
        }
		InitializeGameData();
        State = new GameState();

        _unitIdAllocator = new UnitIdAllocator();

        InitializePlayers();
        InitializeBases();
        InitializeUnits();
		_registrar.Initialize(this);

        _initialized = true;
    }

    private void InitializePlayers()
    {
        if (players == null)
            throw new InvalidOperationException(
                "A PlayerSetup tömb nincs beállítva.");

        foreach (PlayerSetup setup in players)
        {
            if (setup == null)
                throw new InvalidOperationException(
                    "A PlayerSetup tömb null elemet tartalmaz.");

            PlayerState player = new PlayerState(
                setup.playerId,
                setup.playerName);

            State.RegisterPlayer(player);
        }
    }

    private void InitializeBases()
    {
        if (worldGeneration != null)
        {
            InitializeGeneratedWorld();
            return;
        }

        if (bases == null)
            return;

        foreach (BaseController baseController in bases)
        {
            if (baseController == null)
                throw new InvalidOperationException(
                    "A BaseController tömb null elemet tartalmaz.");

            baseController.InitializeFromSceneConfiguration(
                State.Players);

            if (baseController.TryGetComponent(out BaseOwnerView ownerView))
                ownerView.SetLocalPlayer(localPlayerId);

            State.RegisterBase(baseController.Data);
        }
    }

    private void InitializeGeneratedWorld()
    {
        if (worldBuilder == null)
            throw new InvalidOperationException(
                "Generált világhoz WorldSceneBuilder szükséges.");

        if (bases != null && bases.Length > 0)
            throw new InvalidOperationException(
                "Generált világ esetén a Bases tömbnek üresnek kell lennie.");

        WorldGenerationResult result =
            worldGeneration.Generate(State.Players.Players);

        if (!result.Success)
            throw new InvalidOperationException(
                $"A világgenerálás sikertelen ({result.Error}): {result.ErrorMessage}");

        WorldLayout = result.Layout;
        State.World.SetGeneration(WorldLayoutSnapshot.ToState(result.Layout));

        foreach (BaseController baseController in
                 worldBuilder.Build(result.Layout, State.Players, worldGeneration.Settings, localPlayerId))
        {
            State.RegisterBase(baseController.Data);
        }

        // A sárga védőegységek a sárga frakcióhoz tartoznak, nincs játékos tulajdonosuk.
        foreach (UnitGroupMember defender in
                 worldBuilder.SpawnDefenders(result.Layout, worldGeneration.Settings))
        {
            int unitId = _unitIdAllocator.Allocate();

            State.RegisterUnit(new UnitState(unitId, BaseOwnerType.Yellow, 0, defender.Type));
            defender.Initialize(unitId);
        }

        Debug.Log(
            $"Világ generálva: méret={result.Layout.WorldSize}, " +
            $"seed={result.Layout.Seed}, bázisok={result.Layout.Bases.Count}, " +
            $"akadályok={result.Layout.Obstacles.Count}, dekorációk={result.Layout.Decorations.Count}, " +
            $"sárga védőegységek={result.Layout.Defenders.Count}, " +
            $"kísérletek={result.Attempts}");
    }


	/// <summary>
    /// Egység regisztrálása a központi játékállapotba.
    /// A jelenetben elhelyezett és a futás közben létrehozott
    /// egységek is ezt a metódust használják.
    /// </summary>
    internal void RegisterUnit(UnitGroupMember unit)
    {
        if (unit == null)
            throw new System.ArgumentNullException(nameof(unit));

        if (State == null || _unitIdAllocator == null)
            throw new System.InvalidOperationException(
                "A GameBootstrapper még nincs inicializálva.");

        if (unit.IsInitialized)
            return;

        if (unit.Definition == null)
            throw new System.InvalidOperationException(
                $"A(z) {unit.name} egységhez nincs GameObjectDefinition rendelve.");

        int unitId = _unitIdAllocator.Allocate();

        UnitState unitState = new UnitState(
            unitId,
            unit.OwnerPlayerId,
            unit.Type
        );

        State.RegisterUnit(unitState);
        unit.Initialize(unitId);
    }
	
    private void InitializeUnits()
    {
        if (units == null)
            return;

        foreach (UnitGroupMember unit in units)
        {
            if (unit == null)
                throw new InvalidOperationException(
                    "A UnitGroupMember tömb null elemet tartalmaz.");

            int unitId = _unitIdAllocator.Allocate();

            UnitState unitState = new UnitState(
                unitId,
                unit.OwnerPlayerId,
                unit.Type);

            // Domainállapot regisztrációja.
            State.RegisterUnit(unitState);

            // Unity komponens inicializálása.
            unit.Initialize(unitId);
        }
    }
}