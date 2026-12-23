using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class BuildingView : MonoBehaviour
{
    private static readonly Color OutlineColor = new Color32(255, 255, 255, 130);
    private const float OutlineScale = 1.06f;
    private const float PanelGap = 0.1f;

    [SerializeField] private Sprite[] levelSprites;

    private SpriteRenderer spriteRenderer;
    private SpriteRenderer outlineRenderer;
    private BuildingInfoPanel infoPanel;
    private int shownLevel = -1;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        CreateOutline();
    }

    // Kattintással kijelölt épület: az ablaka nyitva van, és a soraira lehet kattintani.
    public bool IsSelected { get; set; }

    public bool ContainsBuilding(Vector2 point)
    {
        Bounds bounds = spriteRenderer.bounds;
        return bounds.Contains(new Vector3(point.x, point.y, bounds.center.z));
    }

    public bool PanelContains(Vector2 point)
    {
        return infoPanel != null && infoPanel.Contains(point);
    }

    public bool ButtonContains(BuildingAction action, Vector2 point)
    {
        return infoPanel != null && infoPanel.RowContains(action, point);
    }

    public void Show(BaseData data, int buildingIndex, IResourceWallet wallet)
    {
        int level = data.GetLevel(buildingIndex);
        SetLevel(level);

        if (infoPanel == null)
        {
            infoPanel = new BuildingInfoPanel(transform, buildingIndex, spriteRenderer.sortingLayerID, spriteRenderer.sortingOrder + 100);
        }

        bool producing = buildingIndex == data.ProducingIndex;
        bool upgrading = buildingIndex == data.UpgradingIndex;
        bool visible = IsSelected || producing || upgrading;

        outlineRenderer.enabled = visible;
        infoPanel.SetVisible(visible);

        if (!visible)
        {
            return;
        }

        Bounds bounds = spriteRenderer.sprite.bounds;
        infoPanel.SetPosition(new Vector2(bounds.center.x, bounds.max.y), PanelGap);
        infoPanel.SetLevel(level);

        ShowProductionRow(data, buildingIndex, wallet);
        ShowUpgradeRow(data, buildingIndex, wallet);

        bool showPreview = upgrading || IsSelected;
        infoPanel.SetPreview(showPreview ? GetSprite(level + 1) : null);
    }

    private void ShowProductionRow(BaseData data, int buildingIndex, IResourceWallet wallet)
    {
        if (buildingIndex == data.ProducingIndex)
        {
            infoPanel.SetRow(BuildingAction.Produce, "Termelés", $"{Mathf.CeilToInt(data.ProductionTimeLeft)} mp", data.ProductionProgress, false);
        }
        else if (!IsSelected)
        {
            infoPanel.SetRow(BuildingAction.Produce, "Termelés: szabad", "", 0f, false);
        }
        else if (data.CheckAction(buildingIndex, BuildingAction.Produce, wallet) == ActionInfo.Available)
        {
            infoPanel.SetRow(BuildingAction.Produce, "Termelés indítása", $"+{data.GetProductionAmount(buildingIndex)}", 0f, true);
        }
        else
        {
            infoPanel.SetRow(BuildingAction.Produce, "Termelés: foglalt", "", 0f, false);
        }
    }

    private void ShowUpgradeRow(BaseData data, int buildingIndex, IResourceWallet wallet)
    {
        int targetLevel = data.GetLevel(buildingIndex) + 1;
        string label = "Fejlesztés: szabad";
        string info = "";
        float progress = 0f;
        bool clickable = false;

        if (buildingIndex == data.UpgradingIndex)
        {
            label = $"Fejlesztés: {targetLevel}. szint";
            info = $"{Mathf.CeilToInt(data.UpgradeTimeLeft)} mp";
            progress = data.UpgradeProgress;
        }
        else if (IsSelected)
        {
            switch (data.CheckAction(buildingIndex, BuildingAction.Upgrade, wallet))
            {
                case ActionInfo.Available:
                    label = $"Fejlesztés: {targetLevel}. szint";
                    info = $"{data.GetUpgradeCost(buildingIndex)} beton";
                    clickable = true;
                    break;

                case ActionInfo.NotEnoughConcrete:
                    label = "Nincs elég beton";
                    info = $"{data.GetUpgradeCost(buildingIndex)} beton";
                    break;

                case ActionInfo.MaxLevelReached:
                    label = "Legmagasabb szint";
                    break;

                default:
                    label = "Fejlesztés: foglalt";
                    break;
            }
        }

        infoPanel.SetRow(BuildingAction.Upgrade, label, info, progress, clickable);
    }

    private Sprite GetSprite(int level)
    {
        if (level < 0 || level >= levelSprites.Length)
        {
            return null;
        }

        return levelSprites[level];
    }

    private void SetLevel(int level)
    {
        if (level == shownLevel || level >= levelSprites.Length)
        {
            return;
        }

        shownLevel = level;
        spriteRenderer.sprite = levelSprites[level];
        outlineRenderer.sprite = levelSprites[level];

        // A nagyítás a sprite közepe körül történjen, ne a pivot körül.
        outlineRenderer.transform.localPosition = -spriteRenderer.sprite.bounds.center * (OutlineScale - 1f);
    }

    private void CreateOutline()
    {
        Material material = new Material(Shader.Find("RTS/WhiteSilhouette"));
        material.color = OutlineColor;

        GameObject outlineObject = new GameObject("Outline");
        outlineObject.transform.SetParent(transform, false);
        outlineObject.transform.localScale = new Vector3(OutlineScale, OutlineScale, 1f);

        outlineRenderer = outlineObject.AddComponent<SpriteRenderer>();
        outlineRenderer.material = material;
        outlineRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
        outlineRenderer.sortingOrder = spriteRenderer.sortingOrder - 1;
        outlineRenderer.enabled = false;
    }
}
