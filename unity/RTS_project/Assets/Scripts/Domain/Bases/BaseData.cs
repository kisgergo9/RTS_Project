using System;

public enum BaseOwnerType
{
    None,
    Player,
    Yellow
}

public class BaseOwner
{
    private BaseOwnerType type;
    private int playerId;

    public BaseOwnerType Type
    {
        get { return type; }
    }

    public int PlayerId
    {
        get { return playerId; }
    }

    public BaseOwner(BaseOwnerType type, int playerId)
    {
        this.type = type;
        this.playerId = playerId;
    }
}

public enum BuildingAction
{
    Produce,
    Upgrade
}

public enum ActionInfo
{
    Available,
    Started,
    ActionRunning,
    MaxLevelReached,
    NotEnoughConcrete,
    NotAllowed
}

public class BaseData
{
    private int baseId;
    private BaseOwner owner;
    private BaseDefinition definition;

    private int[] levels;
    private TurretData[] turrets;

    private int producingIndex = -1;
    private float productionTimeLeft;
    private int productionReward;
    private float productionTimeTotal;

    private int upgradingIndex = -1;
    private float upgradeTimeLeft;
    private float upgradeTimeTotal;

    public int BaseId
    {
        get { return baseId; }
    }

    public BaseOwner Owner
    {
        get { return owner; }
    }

    public int BuildingCount
    {
        get { return levels.Length; }
    }

    public int TurretCount
    {
        get { return turrets.Length; }
    }

    public int ProducingIndex
    {
        get { return producingIndex; }
    }

    public float ProductionTimeLeft
    {
        get { return productionTimeLeft; }
    }

    public int UpgradingIndex
    {
        get { return upgradingIndex; }
    }

    public float UpgradeTimeLeft
    {
        get { return upgradeTimeLeft; }
    }

    public float ProductionProgress
    {
        get { return GetProgress(productionTimeLeft, productionTimeTotal); }
    }

    public float UpgradeProgress
    {
        get { return GetProgress(upgradeTimeLeft, upgradeTimeTotal); }
    }

    public BaseData(int baseId, BaseOwner owner, BaseDefinition definition, int turretSlotCount, int startingTurretCount)
    {
        this.baseId = baseId;
        this.owner = owner;
        this.definition = definition;

        int startLevel;

        switch (owner.Type)
        {
            case BaseOwnerType.Player:
                startLevel = definition.StartingLevelPlayer;
                break;

            default:
                startLevel = definition.StartingLevelOther;
                break;
        }

        levels = new int[definition.Buildings.Length];

        for (int i = 0; i < levels.Length; i++)
        {
            levels[i] = startLevel;
        }

        turrets = new TurretData[turretSlotCount];

        for (int i = 0; i < turrets.Length; i++)
        {
            turrets[i] = new TurretData(i < startingTurretCount ? definition.Turret.Fight.HP : 0f);
        }
    }

    public int GetLevel(int buildingIndex)
    {
        return levels[buildingIndex];
    }

    public TurretData GetTurret(int turretIndex)
    {
        return turrets[turretIndex];
    }

    public static ResourceType GetResource(int buildingIndex)
    {
        return (ResourceType)buildingIndex;
    }

    public void Tick(float deltaTime, IResourceWallet wallet)
    {
        TickProduction(deltaTime, wallet);
        TickUpgrade(deltaTime);
    }

    public int GetProductionAmount(int buildingIndex)
    {
        return definition.Buildings[buildingIndex].productionAmountByLevel[levels[buildingIndex]];
    }

    // A következő szint ára betonban. Csak akkor hívható, ha az épület még fejleszthető.
    public int GetUpgradeCost(int buildingIndex)
    {
        return definition.Buildings[buildingIndex].upgradeCostConcreteByLevel[levels[buildingIndex] + 1];
    }

    // Available, ha a művelet elindítható, különben az ok, amiért nem.
    public ActionInfo CheckAction(int buildingIndex, BuildingAction action, IResourceWallet wallet)
    {
        if (action == BuildingAction.Produce)
        {
            return producingIndex >= 0 ? ActionInfo.ActionRunning : ActionInfo.Available;
        }

        if (levels[buildingIndex] + 1 >= BuildingSettings.LevelCount)
        {
            return ActionInfo.MaxLevelReached;
        }

        if (upgradingIndex >= 0)
        {
            return ActionInfo.ActionRunning;
        }

        if (wallet.GetAmount(ResourceType.Concrete) < GetUpgradeCost(buildingIndex))
        {
            return ActionInfo.NotEnoughConcrete;
        }

        return ActionInfo.Available;
    }

    public ActionInfo StartAction(int buildingIndex, BuildingAction action, IResourceWallet wallet)
    {
        ActionInfo info = CheckAction(buildingIndex, action, wallet);

        if (info != ActionInfo.Available)
        {
            return info;
        }

        if (action == BuildingAction.Produce)
        {
            StartProduction(buildingIndex);
        }
        else
        {
            StartUpgrade(buildingIndex, wallet);
        }

        return ActionInfo.Started;
    }

    // Az utolsó élő torony elestekor a fal leomlik.
    public void DamageTurret(int turretIndex, float damage)
    {
        TurretData turret = turrets[turretIndex];

        if (!turret.IsAlive)
        {
            return;
        }

        turret.TakeDamage(damage);

        if (!turret.IsAlive && !HasAliveTurret())
        {
            Collapse();
        }
    }

    // A fal leomlása: a szintek a felükre csökkennek (felfelé kerekítve), a bázis gazdátlan lesz, a futó műveletek megszakadnak.
    public void Collapse()
    {
        for (int i = 0; i < levels.Length; i++)
        {
            levels[i] = (levels[i] + 1) / 2;
        }

        owner = new BaseOwner(BaseOwnerType.None, 0);

        foreach (TurretData turret in turrets)
        {
            turret.Kill();
        }

        EndProduction();
        EndUpgrade();
    }

    private bool HasAliveTurret()
    {
        foreach (TurretData turret in turrets)
        {
            if (turret.IsAlive)
            {
                return true;
            }
        }

        return false;
    }

    private void TickProduction(float deltaTime, IResourceWallet wallet)
    {
        if (producingIndex < 0)
        {
            return;
        }

        productionTimeLeft -= deltaTime;

        if (productionTimeLeft <= 0f)
        {
            wallet.Add(GetResource(producingIndex), productionReward);
            EndProduction();
        }
    }

    private void TickUpgrade(float deltaTime)
    {
        if (upgradingIndex < 0)
        {
            return;
        }

        upgradeTimeLeft -= deltaTime;

        if (upgradeTimeLeft <= 0f)
        {
            levels[upgradingIndex] += 1;
            EndUpgrade();
        }
    }

    private void StartProduction(int buildingIndex)
    {
        BuildingSettings building = definition.Buildings[buildingIndex];

        producingIndex = buildingIndex;
        productionTimeLeft = building.productionTimeByLevel[levels[buildingIndex]];
        productionTimeTotal = productionTimeLeft;
        productionReward = GetProductionAmount(buildingIndex);
    }

    private void StartUpgrade(int buildingIndex, IResourceWallet wallet)
    {
        BuildingSettings building = definition.Buildings[buildingIndex];

        wallet.TrySpend(ResourceType.Concrete, GetUpgradeCost(buildingIndex));

        upgradingIndex = buildingIndex;
        upgradeTimeLeft = building.upgradeTimeByLevel[levels[buildingIndex] + 1];
        upgradeTimeTotal = upgradeTimeLeft;
    }

    private void EndProduction()
    {
        producingIndex = -1;
        productionTimeLeft = 0f;
    }

    private void EndUpgrade()
    {
        upgradingIndex = -1;
        upgradeTimeLeft = 0f;
    }

    private static float GetProgress(float timeLeft, float timeTotal)
    {
        if (timeTotal <= 0f)
        {
            return 1f;
        }

        return 1f - timeLeft / timeTotal;
    }
}
