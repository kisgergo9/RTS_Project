using UnityEngine;

public sealed class UnitGroupMember : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private GameObjectDefinition definition;

    [Header("Ownership")]
    [SerializeField] private int ownerPlayerId;

    public GameObjectDefinition Definition => definition;
    public UnitType Type => definition != null ? definition.UnitType : default;
    public int OwnerPlayerId => ownerPlayerId;

    private BaseOwnerType baseOwnerType;

    public int UnitId { get; private set; }
    public bool IsInitialized { get; private set; }
    public UnitGroup Group { get; private set; }
    public int FormationSlot { get; private set; }

    private void Start()
    {
        if (!IsInitialized)
        {
            if (GameObjectRegistrar.Instance == null)
            {
                Debug.LogError("Nem található GameObjectRegistrar a jelenetben.", this);
                return;
            }

            GameObjectRegistrar.Instance.RegisterUnit(this);
        }

        Register();
    }

    public void Initialize(int unitId)
    {
        if (IsInitialized)
            throw new System.InvalidOperationException(
                "Az egység már inicializálva van.");

        if (unitId <= 0)
            throw new System.ArgumentOutOfRangeException(nameof(unitId));

        if (definition == null)
            throw new System.InvalidOperationException(
                $"A(z) {name} egységhez nincs GameObjectDefinition rendelve.");

        if (definition.HasMovementDefinition)
        {
            UnitMovement movement = GetComponent<UnitMovement>();

            if (movement == null)
                throw new System.InvalidOperationException(
                    $"A(z) {name} objektum rendelkezik MovementDefinitionnel, " +
                    "de nincs rajta UnitMovement komponens.");

            movement.Initialize(definition.Movement);
        }

        UnitId = unitId;
        IsInitialized = true;
    }

    private void Register()
    {
        if (Group != null)
            return;

        if (UnitGroupManager.Instance == null)
        {
            Debug.LogError("Nem található UnitGroupManager a jelenetben.", this);
            return;
        }

        UnitGroupManager.Instance.CreateSingletonGroup(this);
    }

    public void SetGroup(UnitGroup group, int formationSlot)
    {
        Group = group;
        FormationSlot = formationSlot;
    }

    public void SetGroup(UnitGroup group)
    {
        SetGroup(group, 0);
    }

    public void SetOwner(BaseOwnerType baseOwnerType, int ownerPlayerId)
    {
        this.baseOwnerType = baseOwnerType;
        this.ownerPlayerId = ownerPlayerId;
    }

    private void OnDestroy()
    {
        if (UnitGroupManager.Instance != null)
            UnitGroupManager.Instance.UnregisterMember(this);
    }
}