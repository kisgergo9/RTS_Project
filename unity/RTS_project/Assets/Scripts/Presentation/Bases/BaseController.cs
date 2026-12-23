using System;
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

    private BaseData data;
    private IResourceWallet wallet;

    public BaseData Data => data;

    public BuildingView[] BuildingViews => buildingViews;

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
        UpdateBuildingViews();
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
