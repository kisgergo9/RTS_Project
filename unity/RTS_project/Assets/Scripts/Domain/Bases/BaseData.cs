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
    NotEnoughResources,
    MaxTurretsReached,
    NotAllowed
}

public class BaseData
{
    // A központi épület gombjai: 0 = torony, 1-től a BaseDefinition egységei.
    public const int TurretOption = 0;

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

    private int centralOption = -1;
    private float centralTimeLeft;
    private float centralTimeTotal;
    private int finishedUnit = -1;
    private bool wallUpgraded;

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

    public int CentralOptionCount
    {
        get { return definition.Units.Length + 2; }
    }

    public int WallOption
    {
        get { return definition.Units.Length + 1; }
    }

    public bool WallUpgraded
    {
        get { return wallUpgraded; }
    }

    // A központi épületben most készülő tétel, -1 ha nincs.
    public int CentralOption
    {
        get { return centralOption; }
    }

    public float CentralTimeLeft
    {
        get { return centralTimeLeft; }
    }

    public float CentralProgress
    {
        get { return GetProgress(centralTimeLeft, centralTimeTotal); }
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
        TickCentral(deltaTime);
        TickRegeneration(deltaTime);
    }

    public int GetSteelCost(int option)
    {
        if (option == WallOption)
        {
            return 0;
        }

        return option == TurretOption ? definition.TurretCostSteel : definition.Units[option - 1].costSteel;
    }

    public int GetCoalCost(int option)
    {
        if (option == WallOption)
        {
            return definition.WallUpgradeCostCoal;
        }

        return option == TurretOption ? 0 : definition.Units[option - 1].costCoal;
    }

    // A központi épületben egyszerre egy tétel készülhet, és közben épületet sem lehet fejleszteni.
    public ActionInfo CheckCentral(int option, IResourceWallet wallet)
    {
        if (centralOption >= 0 || upgradingIndex >= 0)
        {
            return ActionInfo.ActionRunning;
        }

        if (option == TurretOption && !HasEmptyTurretSlot())
        {
            return ActionInfo.MaxTurretsReached;
        }

        if (option == WallOption && wallUpgraded)
        {
            return ActionInfo.MaxLevelReached;
        }

        if (wallet.GetAmount(ResourceType.Steel) < GetSteelCost(option)
            || wallet.GetAmount(ResourceType.Coal) < GetCoalCost(option))
        {
            return ActionInfo.NotEnoughResources;
        }

        return ActionInfo.Available;
    }

    public ActionInfo StartCentral(int option, IResourceWallet wallet)
    {
        ActionInfo info = CheckCentral(option, wallet);

        if (info != ActionInfo.Available)
        {
            return info;
        }

        wallet.TrySpend(ResourceType.Steel, GetSteelCost(option));
        wallet.TrySpend(ResourceType.Coal, GetCoalCost(option));

        centralOption = option;
        centralTimeLeft = GetCentralTime(option);
        centralTimeTotal = centralTimeLeft;
        return ActionInfo.Started;
    }

    // Az elkészült egység sorszáma a BaseDefinition egységei között (egyszer adja vissza), -1 ha nincs.
    public int TakeFinishedUnit()
    {
        int unit = finishedUnit;
        finishedUnit = -1;
        return unit;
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

        if (upgradingIndex >= 0 || centralOption >= 0)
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

        turret.TakeDamage(wallUpgraded ? damage * definition.WallDamageMultiplier : damage);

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
        EndCentral();
        finishedUnit = -1;
        wallUpgraded = false;
    }

    private int GetCentralTime(int option)
    {
        if (option == WallOption)
        {
            return definition.WallUpgradeTime;
        }

        return option == TurretOption ? definition.TurretBuildTime : definition.Units[option - 1].buildTime;
    }

    private bool HasEmptyTurretSlot()
    {
        foreach (TurretData turret in turrets)
        {
            if (!turret.IsAlive)
            {
                return true;
            }
        }

        return false;
    }

    // Az új torony az első üres helyre kerül.
    private void BuildTurret()
    {
        foreach (TurretData turret in turrets)
        {
            if (!turret.IsAlive)
            {
                turret.Build(definition.Turret.Fight.HP);
                return;
            }
        }
    }

    private void TickCentral(float deltaTime)
    {
        if (centralOption < 0)
        {
            return;
        }

        centralTimeLeft -= deltaTime;

        if (centralTimeLeft > 0f)
        {
            return;
        }

        if (centralOption == TurretOption)
        {
            BuildTurret();
        }
        else if (centralOption == WallOption)
        {
            wallUpgraded = true;
        }
        else
        {
            finishedUnit = centralOption - 1;
        }

        EndCentral();
    }

    // Csak játékos bázisán gyógyulnak a tornyok.
    private void TickRegeneration(float deltaTime)
    {
        if (owner.Type != BaseOwnerType.Player)
        {
            return;
        }

        foreach (TurretData turret in turrets)
        {
            turret.Regenerate(deltaTime, definition.TurretRegenPerSecond, definition.TurretRegenDelay, definition.Turret.Fight.HP);
        }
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

    private void EndCentral()
    {
        centralOption = -1;
        centralTimeLeft = 0f;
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
