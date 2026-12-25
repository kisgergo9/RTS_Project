using TMPro;
using UnityEngine;

public class BuildingInfoPanel : WorldPanel
{
    private const float Width = 4f;
    private const float Height = 1.5f;
    private const float Margin = 0.2f;

    private const float TitleY = 0.52f;
    private const float DividerY = 0.34f;
    private const float ProductionLabelY = 0.17f;
    private const float ProductionBarY = -0.02f;
    private const float UpgradeLabelY = -0.30f;
    private const float UpgradeBarY = -0.49f;

    private const float TitleFontSize = 2.2f;
    private const float RowFontSize = 1.8f;
    private const float TextHeight = 0.3f;
    private const float BarHeight = 0.08f;

    private const float PreviewSlot = 0.9f;
    private const float PreviewFrameSize = 0.8f;
    private const float PreviewSize = 0.62f;

    private const float ButtonPadding = 0.06f;
    private const float ButtonHeight = 0.4f;

    private static readonly Color ProductionBarColor = new Color32(120, 190, 90, 255);
    private static readonly Color UpgradeBarColor = new Color32(240, 190, 60, 255);

    private class Row
    {
        public TMP_Text label;
        public TMP_Text time;
        public SpriteRenderer fill;
        public SpriteRenderer button;
        public float centerY;
        public float barY;
    }

    private TMP_Text levelText;
    private Row productionRow;
    private Row upgradeRow;
    private GameObject previewRoot;
    private SpriteRenderer previewRenderer;

    private float contentLeft;
    private float contentRight;
    private float rowWidth;

    public BuildingInfoPanel(Transform parent, int buildingIndex, int sortingLayerId, int sortingOrder)
        : base(parent, Width, Height, sortingLayerId, sortingOrder)
    {
        contentLeft = -Width / 2f + Margin;
        contentRight = Width / 2f - Margin - PreviewSlot;
        rowWidth = contentRight - contentLeft;

        CreateBox("Divider", 0f, DividerY, Width - 2f * Margin, Border / 2f, FrameColor, 2);

        TMP_Text titleText = CreateText("Title", contentLeft, TitleY, rowWidth, TextHeight, TitleFontSize, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        titleText.text = BaseController.ResourceNames[buildingIndex].ToUpper();

        levelText = CreateText("Level", Width / 2f - Margin, TitleY, rowWidth, TextHeight, TitleFontSize, TextAlignmentOptions.MidlineRight, FontStyles.Bold);

        productionRow = CreateRow("Production", ProductionLabelY, ProductionBarY, ProductionBarColor);
        upgradeRow = CreateRow("Upgrade", UpgradeLabelY, UpgradeBarY, UpgradeBarColor);

        CreatePreview();

        root.SetActive(false);
    }

    public void SetLevel(int level)
    {
        SetText(levelText, $"{level}. szint");
    }

    public void SetRow(BuildingAction action, string label, string info, float progress, bool clickable)
    {
        Row row = GetRow(action);

        SetText(row.label, label);
        SetText(row.time, info);
        row.label.color = clickable || progress > 0f ? LabelColor : IdleColor;
        row.button.enabled = clickable;

        float fillWidth = rowWidth * Mathf.Clamp01(progress);
        row.fill.transform.localScale = new Vector3(fillWidth, BarHeight, 1f);
        row.fill.transform.localPosition = new Vector3(contentLeft + fillWidth / 2f, row.barY, 0f);
    }

    public bool RowContains(BuildingAction action, Vector2 point)
    {
        Vector3 local = root.transform.InverseTransformPoint(point);

        return root.activeSelf
            && local.x >= contentLeft - ButtonPadding
            && local.x <= contentRight + ButtonPadding
            && Mathf.Abs(local.y - GetRow(action).centerY) <= ButtonHeight / 2f;
    }

    public void SetPreview(Sprite sprite)
    {
        previewRoot.SetActive(sprite != null);

        if (sprite == null || previewRenderer.sprite == sprite)
        {
            return;
        }

        Fit(previewRenderer, sprite, PreviewSize);
    }

    private Row GetRow(BuildingAction action)
    {
        return action == BuildingAction.Produce ? productionRow : upgradeRow;
    }

    private Row CreateRow(string name, float labelY, float barY, Color barColor)
    {
        Row row = new Row();
        row.barY = barY;
        row.centerY = (labelY + barY) / 2f + ButtonPadding / 2f;
        row.button = CreateBox(name + "Button", contentLeft + rowWidth / 2f, row.centerY, rowWidth + 2f * ButtonPadding, ButtonHeight, ButtonColor, 2);
        row.label = CreateText(name + "Label", contentLeft, labelY, rowWidth, TextHeight, RowFontSize, TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
        row.time = CreateText(name + "Time", contentRight, labelY, rowWidth, TextHeight, RowFontSize, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
        row.time.color = Color.white;

        CreateBox(name + "BarBack", contentLeft + rowWidth / 2f, barY, rowWidth, BarHeight, BarBackColor, 3);
        row.fill = CreateBox(name + "BarFill", contentLeft, barY, 0f, BarHeight, barColor, 4);

        return row;
    }

    private void CreatePreview()
    {
        float x = (contentRight + Width / 2f - Border) / 2f;
        float y = (DividerY - (Height / 2f - Border)) / 2f;

        previewRoot = new GameObject("UpgradePreview");
        previewRoot.transform.SetParent(root.transform, false);
        previewRoot.transform.localPosition = new Vector3(x, y, 0f);

        CreateBox("PreviewFrame", previewRoot.transform, 0f, 0f, PreviewFrameSize, PreviewFrameSize, FrameColor, 2);
        CreateBox("PreviewBackground", previewRoot.transform, 0f, 0f, PreviewFrameSize - 2f * Border, PreviewFrameSize - 2f * Border, BackgroundColor, 3);
        previewRenderer = CreateImage("Sprite", previewRoot.transform, 0f, 0f, 4);

        previewRoot.SetActive(false);
    }
}
