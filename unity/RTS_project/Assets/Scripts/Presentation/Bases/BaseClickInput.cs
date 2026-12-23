using UnityEngine;
using UnityEngine.InputSystem;

// Bal kattintás a saját bázis épületén megnyitja az ablakát, a gombjaira kattintva indul
// a termelés, a fejlesztés, a toronyépítés vagy a gyártás. Máshova kattintva az ablak bezárul.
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
        CentralBuildingView central = controller.CentralView;

        // A nyitott ablak eltakarhat egy másik épületet, ezért az ablak az első.
        if (selectedIndex == views.Length && central.PanelContains(point))
        {
            int option = central.ButtonAt(point);

            if (option >= 0)
            {
                controller.StartCentral(option);
            }

            return;
        }

        if (selectedIndex >= 0 && selectedIndex < views.Length && views[selectedIndex].PanelContains(point))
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

        int index = System.Array.FindIndex(views, view => view.ContainsBuilding(point));

        if (index < 0 && central.ContainsBuilding(point))
        {
            index = views.Length;
        }

        Select(index);
    }

    // -1: nincs kijelölt épület, a termelőépületek száma: a központi épület.
    private void Select(int index)
    {
        selectedIndex = index;

        BuildingView[] views = controller.BuildingViews;

        for (int i = 0; i < views.Length; i++)
        {
            views[i].IsSelected = i == index;
        }

        controller.CentralView.IsSelected = index == views.Length;
    }
}
