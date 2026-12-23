using UnityEngine;
using UnityEngine.InputSystem;

// Bal kattintás a saját bázis épületén megnyitja az ablakát, a soraira kattintva indul
// a termelés vagy a fejlesztés. Máshova kattintva az ablak bezárul.
[RequireComponent(typeof(BaseController))]
[RequireComponent(typeof(BaseOwnerView))]
public class BaseClickInput : MonoBehaviour
{
    private BaseController controller;
    private BaseOwnerView ownerView;
    private int selectedIndex = -1;

    private void Awake()
    {
        controller = GetComponent<BaseController>();
        ownerView = GetComponent<BaseOwnerView>();
    }

    private void Update()
    {
        if (!controller.IsInitialized)
        {
            return;
        }

        // Ha a bázis közben gazdát cserélt vagy leomlott, az ablak bezárul.
        if (!ownerView.IsOwnedByLocalPlayer)
        {
            Select(-1);
            return;
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Camera.main != null)
        {
            Click(Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue()));
        }
    }

    private void Click(Vector2 point)
    {
        BuildingView[] views = controller.BuildingViews;

        // A nyitott ablak eltakarhat egy másik épületet, ezért az ablak az első.
        if (selectedIndex >= 0 && views[selectedIndex].PanelContains(point))
        {
            if (views[selectedIndex].ButtonContains(BuildingAction.Produce, point))
            {
                controller.StartAction(selectedIndex, BuildingAction.Produce);
            }
            else if (views[selectedIndex].ButtonContains(BuildingAction.Upgrade, point))
            {
                controller.StartAction(selectedIndex, BuildingAction.Upgrade);
            }

            return;
        }

        Select(System.Array.FindIndex(views, view => view.ContainsBuilding(point)));
    }

    // -1: nincs kijelölt épület.
    private void Select(int index)
    {
        selectedIndex = index;

        BuildingView[] views = controller.BuildingViews;

        for (int i = 0; i < views.Length; i++)
        {
            views[i].IsSelected = i == index;
        }
    }
}
