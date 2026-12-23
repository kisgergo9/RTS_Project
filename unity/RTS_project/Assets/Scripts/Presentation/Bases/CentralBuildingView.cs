using UnityEngine;

// A központi épület: kattintásra itt lehet tornyot építeni és egységet gyártani.
[RequireComponent(typeof(SpriteRenderer))]
public class CentralBuildingView : MonoBehaviour
{
    private const float PanelGap = 0.1f;
    // A nyitott ablak a többi épület ablaka fölé kerül.
    private const int PanelOrder = 200;

    private SpriteRenderer spriteRenderer;
    private BuildingOutline outline;
    private CentralPanel panel;
    private CentralProgressPanel progressPanel;

    // Kattintással kijelölt épület: az ablaka nyitva van, és a gombjaira lehet kattintani.
    public bool IsSelected { get; set; }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        outline = new BuildingOutline(spriteRenderer);
    }

    public bool ContainsBuilding(Vector2 point)
    {
        Bounds bounds = spriteRenderer.bounds;
        return bounds.Contains(new Vector3(point.x, point.y, bounds.center.z));
    }

    public bool PanelContains(Vector2 point)
    {
        return panel != null && panel.Contains(point);
    }

    public int ButtonAt(Vector2 point)
    {
        return panel != null ? panel.ButtonAt(point) : -1;
    }

    public void Show(BaseData data, BaseDefinition definition, IResourceWallet wallet)
    {
        if (panel == null)
        {
            CreatePanels(data.CentralOptionCount);
        }

        bool producing = data.CentralOption >= 0;

        outline.Visible = IsSelected || producing;
        panel.SetVisible(IsSelected);
        progressPanel.SetVisible(!IsSelected && producing);

        if (IsSelected)
        {
            for (int i = 0; i < data.CentralOptionCount; i++)
            {
                ShowButton(i, data, definition, wallet);
            }

            panel.SetStatus(GetStatusText(data, definition), producing ? data.CentralProgress : 0f);
        }
        else if (producing)
        {
            progressPanel.SetStatus(GetStatusText(data, definition), data.CentralProgress);
        }
    }

    private void CreatePanels(int buttonCount)
    {
        int layer = spriteRenderer.sortingLayerID;
        int order = spriteRenderer.sortingOrder + PanelOrder;
        Bounds bounds = spriteRenderer.sprite.bounds;

        panel = new CentralPanel(transform, buttonCount, layer, order);
        panel.SetPosition(new Vector2(bounds.center.x, bounds.max.y), PanelGap);

        progressPanel = new CentralProgressPanel(transform, layer, order);
        progressPanel.SetPositionBelow(new Vector2(bounds.center.x, bounds.min.y), PanelGap);
    }

    private void ShowButton(int option, BaseData data, BaseDefinition definition, IResourceWallet wallet)
    {
        ActionInfo info = data.CheckCentral(option, wallet);
        string cost = info == ActionInfo.MaxTurretsReached ? "nincs hely" : GetCostText(data, option);
        bool clickable = info == ActionInfo.Available;
        bool missing = info == ActionInfo.NotEnoughResources;

        if (option == BaseData.TurretOption)
        {
            panel.SetButton(option, "Torony", cost, definition.TurretIcon, null, Vector2.zero, clickable, missing);
        }
        else
        {
            UnitProductionSettings unit = definition.Units[option - 1];
            Transform turret = unit.prefab.transform.Find("TurretPivot");
            Vector2 topOffset = turret == null ? Vector2.zero : turret.localPosition;
            panel.SetButton(option, GetName(definition, option), cost, unit.icon, unit.iconTop, topOffset, clickable, missing);
        }
    }

    private static string GetStatusText(BaseData data, BaseDefinition definition)
    {
        if (data.CentralOption >= 0)
        {
            return $"{GetName(definition, data.CentralOption)}: {Mathf.CeilToInt(data.CentralTimeLeft)} mp";
        }

        return data.UpgradingIndex >= 0 ? "Foglalt: épületfejlesztés folyik" : "";
    }

    private static string GetName(BaseDefinition definition, int option)
    {
        return option == BaseData.TurretOption ? "Torony" : definition.Units[option - 1].prefab.Definition.DisplayName;
    }

    private static string GetCostText(BaseData data, int option)
    {
        int steel = data.GetSteelCost(option);
        int coal = data.GetCoalCost(option);

        return coal > 0 ? $"{steel} acél\n{coal} szén" : $"{steel} acél";
    }
}
