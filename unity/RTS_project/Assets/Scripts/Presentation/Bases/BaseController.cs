using System;
using System.Collections;
using UnityEngine;


public class BaseController : MonoBehaviour
{
    public static readonly string[] ResourceNames = { "Szén", "Acél", "Olaj", "Beton" };

    [SerializeField] private int baseId;
    [SerializeField] private BaseOwnerType startingOwnerType;
    [SerializeField] private int startingPlayerId;

    [SerializeField] private BaseDefinition definition;
    [SerializeField] private BuildingView[] buildingViews;
    [SerializeField] private BaseTurretView[] turretViews;
    [SerializeField] private CentralBuildingView centralView;

    // Itt jelenik meg az elkészült egység, és innen indul a kijárata felé.
    [SerializeField] private Transform unitSpawn;
    [SerializeField] private Transform gate;
    [SerializeField] private Transform groundExit;
    [SerializeField] private Transform apcExit;

    private BaseData data;
    private IResourceWallet wallet;

    public BaseData Data => data;

    public BuildingView[] BuildingViews => buildingViews;

    public CentralBuildingView CentralView => centralView;

    // A tulajdonos készlete (PlayerState), nem játékos tulajdonú bázison null.
    public IResourceWallet Wallet => wallet;

    public bool IsInitialized => data != null;

    // A GameBootstrapper hívja meg a játék inicializálásakor.
    public void InitializeFromSceneConfiguration(PlayerRegistry players)
    {
        if (players == null)
            throw new ArgumentNullException(nameof(players));

        BaseOwner owner = CreateStartingOwner();

        IResourceWallet assignedWallet = null;

        if (owner.Type == BaseOwnerType.Player)
        {
            PlayerState player = players.GetPlayer(owner.PlayerId);
            assignedWallet = player;
        }

        Initialize(
            baseId,
            owner,
            transform.position,
            assignedWallet
        );
    }

    // Világgenerálás esetén is ezt lehet majd használni.
    public void Initialize(int id,BaseOwner owner,Vector2 position,IResourceWallet resourceWallet)
    {
        if (IsInitialized)
        {
            throw new InvalidOperationException(
                $"A bázis már inicializálva van. BaseId: {data.BaseId}");
        }

        if (owner == null)
            throw new ArgumentNullException(nameof(owner));

        if (definition == null)
        {
            throw new InvalidOperationException(
                $"A bázishoz nincs BaseDefinition hozzárendelve: {name}");
        }

        wallet = resourceWallet;

        transform.position = new Vector3(
            position.x,
            position.y,
            transform.position.z
        );

        // A nézeteket az Update frissíti: az Awake-ből hívott inicializáláskor még nem biztos, hogy készen állnak.
        data = new BaseData(id, owner, definition, turretViews.Length, GetStartingTurretCount(owner.Type));
    }

    // Játékos bázisán a definíció adja a tornyok számát. Sárga bázison a világgenerátor
    // kapcsolja be az erőssége szerinti számú tornyot. Gazdátlan bázison nincs torony.
    private int GetStartingTurretCount(BaseOwnerType ownerType)
    {
        switch (ownerType)
        {
            case BaseOwnerType.Player:
                return definition.StartingTurretCount;

            case BaseOwnerType.Yellow:
                return CountActiveTurrets();

            default:
                return 0;
        }
    }

    private int CountActiveTurrets()
    {
        int count = 0;

        foreach (BaseTurretView turretView in turretViews)
        {
            if (turretView.gameObject.activeInHierarchy)
            {
                count++;
            }
        }

        return count;
    }

    private BaseOwner CreateStartingOwner()
    {
        int playerId = startingOwnerType == BaseOwnerType.Player
            ? startingPlayerId
            : 0;

        return new BaseOwner(startingOwnerType, playerId);
    }

    private void Update()
    {
        if (!IsInitialized)
            return;

        data.Tick(Time.deltaTime, wallet);

        int finishedUnit = data.TakeFinishedUnit();

        if (finishedUnit >= 0)
        {
            SpawnUnit(finishedUnit);
        }

        UpdateBuildingViews();
        centralView.Show(data, definition, wallet);
        UpdateTurretViews();
    }

    public ActionInfo StartAction(int buildingIndex, BuildingAction action)
    {
        if (!IsInitialized)
        {
            throw new InvalidOperationException(
                "A bázis még nincs inicializálva.");
        }

        // Termelni és fejleszteni csak játékos tulajdonú bázison lehet.
        if (data.Owner.Type != BaseOwnerType.Player)
        {
            return ActionInfo.NotAllowed;
        }

        return data.StartAction(buildingIndex, action, wallet);
    }

    // Torony építése vagy egység gyártása a központi épületben.
    public ActionInfo StartCentral(int option)
    {
        if (data.Owner.Type != BaseOwnerType.Player)
        {
            return ActionInfo.NotAllowed;
        }

        return data.StartCentral(option, wallet);
    }

    private void SpawnUnit(int unitIndex)
    {
        UnitGroupMember prefab = definition.Units[unitIndex].prefab;
        UnitGroupMember unit = Instantiate(prefab, unitSpawn.position, prefab.transform.rotation);
        unit.SetOwner(BaseOwnerType.Player, data.Owner.PlayerId);

        // A falakon nincs ütközés, ezért mindenki a kapun (a két fal közti résen) megy ki.
        Vector2[] route = unit.Type == UnitType.APC
            ? new Vector2[] { gate.position, apcExit.position }
            : new Vector2[] { gate.position, apcExit.position, groundExit.position };
        route[route.Length - 1] = FindFreeSpot(route[route.Length - 1]);

        StartCoroutine(DriveOut(unit, route));
    }

    // A Spawn pont a bázis mozgást tiltó területén (Blocker) belül van, ahonnan az egység
    // elakadna, ezért a kijáratig a bázis viszi ki, onnan irányítható szabadon.
    private IEnumerator DriveOut(UnitGroupMember unit, Vector2[] route)
    {
        DirectionalSpriteRenderer hull = unit.GetComponent<DirectionalSpriteRenderer>();
        float speed = unit.Definition.Movement.MoveSpeed;

        foreach (Vector2 point in route)
        {
            if (unit == null)
            {
                yield break;
            }

            Vector2 direction = point - (Vector2)unit.transform.position;
            hull.SetAngle(Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg);

            while (unit != null && (Vector2)unit.transform.position != point)
            {
                unit.transform.position = Vector2.MoveTowards(unit.transform.position, point, speed * Time.deltaTime);
                yield return null;
            }
        }
    }

    // Ha a kijáratnál már áll egység, az új tőle balra, a bázistól kifelé áll meg.
    private static Vector2 FindFreeSpot(Vector2 spot)
    {
        while (Array.Exists(Physics2D.OverlapCircleAll(spot, 0.4f), hit => hit.GetComponentInParent<UnitGroupMember>() != null))
        {
            spot += Vector2.left * 0.8f;
        }

        return spot;
    }

    private void UpdateBuildingViews()
    {
        int count = Mathf.Min(buildingViews.Length, data.BuildingCount);

        for (int i = 0; i < count; i++)
        {
            if (buildingViews[i] != null)
            {
                buildingViews[i].Show(data, i, wallet);
            }
        }
    }

    private void UpdateTurretViews()
    {
        for (int i = 0; i < turretViews.Length; i++)
        {
            turretViews[i].Show(data.GetTurret(i));
        }
    }
}
