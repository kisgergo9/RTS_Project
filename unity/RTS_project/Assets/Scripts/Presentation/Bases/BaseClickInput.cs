using UnityEngine;
using UnityEngine.InputSystem;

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
