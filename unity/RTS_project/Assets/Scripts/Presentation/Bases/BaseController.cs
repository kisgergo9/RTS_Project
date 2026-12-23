using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class BaseController : MonoBehaviour
{
    private static readonly Vector2 GroundParkingOffset = new Vector2(-0.5f, -0.3f);
    private static readonly Vector2 ApcParkingOffset = new Vector2(0f, -0.5f);
    private const float ParkingRadius = 8f;

    public static readonly string[] ResourceNames = { "Szén", "Acél", "Olaj", "Beton" };

    [SerializeField] private int baseId;
    [SerializeField] private BaseOwnerType startingOwnerType;
    [SerializeField] private int startingPlayerId;

    [SerializeField] private BaseDefinition definition;
    [SerializeField] private BuildingView[] buildingViews;
    [SerializeField] private BaseTurretView[] turretViews;
    [SerializeField] private CentralBuildingView centralView;

    [SerializeField] private Transform unitSpawn;
    [SerializeField] private Transform gate;
    [SerializeField] private Transform groundExit;
    [SerializeField] private Transform apcExit;

    private BaseData data;
    private IResourceWallet wallet;

    public BaseData Data => data;

    public BuildingView[] BuildingViews => buildingViews;

    public CentralBuildingView CentralView => centralView;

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

        data = new BaseData(id, owner, definition, turretViews.Length, GetStartingTurretCount(owner.Type));
    }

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

        if (data.Owner.Type != BaseOwnerType.Player)
        {
            return ActionInfo.NotAllowed;
        }

        return data.StartAction(buildingIndex, action, wallet);
    }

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

        Vector2 parking = unit.Type == UnitType.APC
            ? (Vector2)apcExit.position + ApcParkingOffset
            : (Vector2)groundExit.position + GroundParkingOffset;

        UnitGroup group = FindWaitingGroup(unit, parking);
        Vector2 destination = group != null && group.TryGetJoinSlot(unit, out _, out Vector3 slot)
            ? (Vector2)slot
            : FindFreeSpot(unit, parking);

        Vector2[] route = { gate.position, apcExit.position, destination };
        StartCoroutine(DriveOut(unit, route, group));
    }

    private IEnumerator DriveOut(UnitGroupMember unit, Vector2[] route, UnitGroup group)
    {
        DirectionalSpriteRenderer hull = unit.GetComponent<DirectionalSpriteRenderer>();
        float speed = unit.Definition.Movement.MoveSpeed;

        UnitMovement movement = unit.GetComponent<UnitMovement>();
        movement.enabled = false;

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

        if (unit == null)
        {
            yield break;
        }

        movement.enabled = true;

        if (group != null && !unit.Group.IsMoving && group.TryGetJoinSlot(unit, out _, out Vector3 slot)
            && Vector2.Distance(unit.transform.position, slot) < 1f)
        {
            UnitGroupManager.Instance.MergeNewestMember(unit.Group, group);
        }
    }

    private static UnitGroup FindWaitingGroup(UnitGroupMember unit, Vector2 parking)
    {
        foreach (UnitGroupMember other in FindObjectsByType<UnitGroupMember>(FindObjectsSortMode.None))
        {
            if (other != unit && other.Definition == unit.Definition && other.OwnerPlayerId == unit.OwnerPlayerId
                && other.Group != null && !other.Group.IsMoving && !other.Group.IsFull
                && Vector2.Distance(other.transform.position, parking) < ParkingRadius)
            {
                return other.Group;
            }
        }

        return null;
    }

    private static Vector2 FindFreeSpot(UnitGroupMember unit, Vector2 parking)
    {
        UnitCollisionHandler collision = unit.GetComponent<UnitCollisionHandler>();

        IEnumerable<Vector2> spots = Enumerable.Range(0, 30)
            .Select(i => parking + new Vector2(-(i % 3) * 1.6f, -(i / 3) * 0.9f))
            .OrderBy(spot => Vector2.Distance(spot, parking));

        foreach (Vector2 spot in spots)
        {
            bool taken = Array.Exists(Physics2D.OverlapCircleAll(spot, 0.7f), hit => hit.GetComponentInParent<UnitGroupMember>() != null);

            if (!taken && collision.CanOccupyPosition(spot))
            {
                return spot;
            }
        }

        return parking;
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
