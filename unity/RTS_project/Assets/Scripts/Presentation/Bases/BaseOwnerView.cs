using TMPro;
using UnityEngine;

[RequireComponent(typeof(BaseController))]
public class BaseOwnerView : MonoBehaviour
{
    [SerializeField] private Animator clothAnimator;
    [SerializeField] private GameObject wall;
    [SerializeField] private GameObject upgradedWall;
    [SerializeField] private TMP_Text ownerText;

    [SerializeField] private string ownFlagState = "FlagClothAnim";
    [SerializeField] private string enemyFlagState = "FlagClothEnemy";
    [SerializeField] private string yellowFlagState = "FlagClothYellow";

    private BaseController controller;
    private BaseOwner shownOwner;
    private int localPlayerId;

    public void SetLocalPlayer(int playerId)
    {
        localPlayerId = playerId;
        shownOwner = null;
    }

    public bool IsOwnedByLocalPlayer
    {
        get
        {
            BaseOwner owner = controller.Data.Owner;
            return owner.Type == BaseOwnerType.Player && owner.PlayerId == localPlayerId;
        }
    }

    private void Awake()
    {
        controller = GetComponent<BaseController>();
    }

    private void Update()
    {
        BaseOwner owner = controller.Data.Owner;

        ShowWall(owner);

        if (owner == shownOwner)
        {
            return;
        }

        shownOwner = owner;

        ShowFlag(owner);
        ShowOwnerText(owner);
    }

    private void ShowFlag(BaseOwner owner)
    {
        string state = null;

        switch (owner.Type)
        {
            case BaseOwnerType.Player:
                state = owner.PlayerId == localPlayerId ? ownFlagState : enemyFlagState;
                break;

            case BaseOwnerType.Yellow:
                state = yellowFlagState;
                break;
        }

        clothAnimator.gameObject.SetActive(state != null);

        if (state != null)
        {
            clothAnimator.Play(state);
        }
    }

    // Gazdátlan bázison nincs fal.
    private void ShowWall(BaseOwner owner)
    {
        bool hasWall = owner.Type != BaseOwnerType.None;

        wall.SetActive(hasWall && !controller.Data.WallUpgraded);
        upgradedWall.SetActive(hasWall && controller.Data.WallUpgraded);
    }

    private void ShowOwnerText(BaseOwner owner)
    {
        switch (owner.Type)
        {
            case BaseOwnerType.Player:
                ownerText.text = $"Játékos {owner.PlayerId}";
                break;

            case BaseOwnerType.Yellow:
                ownerText.text = "Sárga";
                break;

            default:
                ownerText.text = "Gazdátlan";
                break;
        }
    }
}
