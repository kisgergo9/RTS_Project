using TMPro;
using UnityEngine;

// A központi épület ablaka: a torony és a gyártható egységek gombjai sorokban,
// alattuk a készülő tétel és az előrehaladása.
public class CentralPanel : WorldPanel
{
    private const float ButtonWidth = 1.25f;
    private const float ButtonHeight = 1.45f;
    private const float Gap = 0.1f;
    private const float Margin = 0.15f;
    private const int Columns = 5;

    // A gombok fölötti cím és az alattuk lévő állapotsor helye.
    private const float Header = 0.48f;
    private const float Footer = 0.42f;
    private const float BarHeight = 0.08f;

    // A gomb közepéhez képest.
    private const float IconY = 0.37f;
    private const float IconWidth = 1.1f;
    private const float IconHeight = 0.6f;
    private const float NameY = -0.12f;
    private const float CostY = -0.44f;

    private static readonly Color MissingColor = new Color32(220, 120, 100, 255);

    private class Button
    {
        public Vector2 center;
        public SpriteRenderer background;
        public SpriteRenderer icon;
        public SpriteRenderer iconTop;
        public TMP_Text name;
        public TMP_Text cost;
    }

    private readonly Button[] buttons;
    private readonly TMP_Text statusText;
    private readonly SpriteRenderer barFill;
    private readonly float barWidth;

    public CentralPanel(Transform parent, int buttonCount, int sortingLayerId, int sortingOrder)
        : base(parent, GetWidth(buttonCount), GetHeight(buttonCount), sortingLayerId, sortingOrder)
    {
        float top = GetHeight(buttonCount) / 2f;
        barWidth = GetWidth(buttonCount) - 2f * Margin;
        float barY = -top + 0.12f;

        CreateBox("Divider", 0f, top - 0.4f, barWidth, Border / 2f, FrameColor, 2);
        CreateText("Title", -barWidth / 2f, top - 0.22f, barWidth, 0.3f, 2.2f, TextAlignmentOptions.MidlineLeft, FontStyles.Bold).text = "KÖZPONT";

        buttons = new Button[buttonCount];

        for (int i = 0; i < buttonCount; i++)
        {
            float x = -barWidth / 2f + ButtonWidth / 2f + i % Columns * (ButtonWidth + Gap);
            float y = top - Header - ButtonHeight / 2f - i / Columns * (ButtonHeight + Gap);
            buttons[i] = CreateButton(i, new Vector2(x, y));
        }

        statusText = CreateText("Status", 0f, -top + 0.27f, barWidth, 0.2f, 1.4f, TextAlignmentOptions.Center, FontStyles.Normal);
        CreateBox("BarBack", 0f, barY, barWidth, BarHeight, BarBackColor, 2);
        barFill = CreateBox("BarFill", 0f, barY, 0f, BarHeight, ProgressColor, 3);

        root.SetActive(false);
    }

    public void SetButton(int index, string name, string cost, Sprite icon, Sprite iconTop, Vector2 topOffset, bool clickable, bool missing)
    {
        Button button = buttons[index];

        button.background.color = clickable ? ButtonColor : BarBackColor;
        SetText(button.name, name);
        SetText(button.cost, cost);
        button.name.color = clickable ? LabelColor : IdleColor;
        button.cost.color = missing ? MissingColor : button.name.color;

        if (button.icon.sprite != icon)
        {
            ShowIcon(button, icon, iconTop, topOffset);
        }
    }

    public void SetStatus(string text, float progress)
    {
        SetText(statusText, text);
        SetBarFill(barFill, barWidth, progress);
    }

    // A ponton lévő gomb sorszáma, -1 ha nincs.
    public int ButtonAt(Vector2 point)
    {
        Vector3 local = root.transform.InverseTransformPoint(point);

        if (!root.activeSelf)
        {
            return -1;
        }

        return System.Array.FindIndex(buttons, button =>
            Mathf.Abs(local.x - button.center.x) <= ButtonWidth / 2f && Mathf.Abs(local.y - button.center.y) <= ButtonHeight / 2f);
    }

    private static float GetWidth(int buttonCount)
    {
        int columns = Mathf.Min(buttonCount, Columns);
        return columns * ButtonWidth + (columns - 1) * Gap + 2f * Margin;
    }

    private static float GetHeight(int buttonCount)
    {
        int rows = (buttonCount + Columns - 1) / Columns;
        return Header + rows * ButtonHeight + (rows - 1) * Gap + Footer;
    }

    // A test és a torony együtt, arányosan befér az ikon helyére.
    // A torony a prefabban beállított eltolással kerül a testre.
    private static void ShowIcon(Button button, Sprite icon, Sprite iconTop, Vector2 topOffset)
    {
        button.icon.sprite = icon;
        button.iconTop.sprite = iconTop;

        if (icon == null)
        {
            return;
        }

        Rect area = VisibleArea(icon);

        if (iconTop != null)
        {
            Rect top = VisibleArea(iconTop);
            top.position += topOffset;
            area = Rect.MinMaxRect(Mathf.Min(area.xMin, top.xMin), Mathf.Min(area.yMin, top.yMin),
                Mathf.Max(area.xMax, top.xMax), Mathf.Max(area.yMax, top.yMax));
        }

        float scale = Mathf.Min(IconWidth / area.width, IconHeight / area.height);
        Vector2 position = button.center + new Vector2(0f, IconY) - area.center * scale;

        button.icon.transform.localScale = new Vector3(scale, scale, 1f);
        button.icon.transform.localPosition = position;
        button.iconTop.transform.localScale = new Vector3(scale, scale, 1f);
        button.iconTop.transform.localPosition = position + topOffset * scale;
    }

    // A kép átlátszó szegély nélküli része, a kép középpontjához képest.
    private static Rect VisibleArea(Sprite sprite)
    {
        Vector2 min = sprite.vertices[0];
        Vector2 max = min;

        foreach (Vector2 vertex in sprite.vertices)
        {
            min = Vector2.Min(min, vertex);
            max = Vector2.Max(max, vertex);
        }

        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private Button CreateButton(int index, Vector2 center)
    {
        float x = center.x;
        float y = center.y;

        Button button = new Button();
        button.center = center;
        button.background = CreateBox($"Button{index}", x, y, ButtonWidth, ButtonHeight, BarBackColor, 2);
        button.icon = CreateImage($"Icon{index}", root.transform, x, y, 3);
        button.iconTop = CreateImage($"IconTop{index}", root.transform, x, y, 4);
        button.name = CreateText($"Name{index}", x, y + NameY, ButtonWidth, 0.25f, 1.5f, TextAlignmentOptions.Center, FontStyles.Bold);
        button.cost = CreateText($"Cost{index}", x, y + CostY, ButtonWidth, 0.4f, 1.3f, TextAlignmentOptions.Center, FontStyles.Normal);

        return button;
    }
}
