using TMPro;
using UnityEngine;

// A bázis épületei fölötti ablakok közös része: keret, szöveg, elhelyezés, kattintás.
public abstract class WorldPanel
{
    protected const float Border = 0.04f;
    private const float PanelScale = 0.5f;

    protected static readonly Color FrameColor = new Color32(120, 120, 120, 200);
    protected static readonly Color BackgroundColor = new Color32(0, 0, 0, 170);
    protected static readonly Color BarBackColor = new Color32(60, 60, 60, 255);
    protected static readonly Color LabelColor = new Color32(215, 220, 205, 255);
    protected static readonly Color IdleColor = new Color32(120, 128, 115, 255);
    protected static readonly Color ButtonColor = new Color32(95, 115, 80, 200);
    protected static readonly Color ProgressColor = new Color32(120, 190, 90, 255);

    private static Sprite whiteSprite;

    protected readonly GameObject root;
    protected readonly int sortingLayerId;
    protected readonly int sortingOrder;

    private readonly float width;
    private readonly float height;

    protected WorldPanel(Transform parent, float width, float height, int sortingLayerId, int sortingOrder)
    {
        this.width = width;
        this.height = height;
        this.sortingLayerId = sortingLayerId;
        this.sortingOrder = sortingOrder;

        root = new GameObject("InfoPanel");
        root.transform.SetParent(parent, false);

        // A szülő méretétől függetlenül ugyanakkora legyen az ablak.
        Vector3 parentScale = parent.lossyScale;
        root.transform.localScale = new Vector3(PanelScale / parentScale.x, PanelScale / parentScale.y, 1f);

        CreateBox("Frame", 0f, 0f, width, height, FrameColor, 0);
        CreateBox("Background", 0f, 0f, width - 2f * Border, height - 2f * Border, BackgroundColor, 1);
    }

    // Az ablak az épület teteje fölött, annak közepén áll; a távolság világegységben van megadva.
    public void SetPosition(Vector2 topCenter, float gap)
    {
        float parentScaleY = root.transform.parent.lossyScale.y;
        float distance = (gap + height * PanelScale / 2f) / parentScaleY;

        root.transform.localPosition = new Vector3(topCenter.x, topCenter.y + distance, 0f);
    }

    public void SetPositionBelow(Vector2 bottomCenter, float gap)
    {
        SetPosition(bottomCenter, -gap - height * PanelScale);
    }

    public void SetVisible(bool visible)
    {
        root.SetActive(visible);
    }

    // A pont világkoordinátában van.
    public bool Contains(Vector2 point)
    {
        Vector3 local = root.transform.InverseTransformPoint(point);
        return root.activeSelf && Mathf.Abs(local.x) <= width / 2f && Mathf.Abs(local.y) <= height / 2f;
    }

    protected static void SetText(TMP_Text text, string value)
    {
        if (text.text != value)
        {
            text.text = value;
        }
    }

    // A középre igazított sáv balról töltődik.
    protected static void SetBarFill(SpriteRenderer fill, float barWidth, float progress)
    {
        float fillWidth = barWidth * Mathf.Clamp01(progress);
        fill.transform.localScale = new Vector3(fillWidth, fill.transform.localScale.y, 1f);
        fill.transform.localPosition = new Vector3(-barWidth / 2f + fillWidth / 2f, fill.transform.localPosition.y, 0f);
    }

    protected SpriteRenderer CreateBox(string name, float x, float y, float boxWidth, float boxHeight, Color color, int order)
    {
        return CreateBox(name, root.transform, x, y, boxWidth, boxHeight, color, order);
    }

    protected SpriteRenderer CreateBox(string name, Transform parent, float x, float y, float boxWidth, float boxHeight, Color color, int order)
    {
        SpriteRenderer renderer = CreateImage(name, parent, x, y, order);
        renderer.transform.localScale = new Vector3(boxWidth, boxHeight, 1f);
        renderer.sprite = GetWhiteSprite();
        renderer.color = color;

        return renderer;
    }

    protected SpriteRenderer CreateImage(string name, Transform parent, float x, float y, int order)
    {
        GameObject image = new GameObject(name);
        image.transform.SetParent(parent, false);
        image.transform.localPosition = new Vector3(x, y, 0f);

        SpriteRenderer renderer = image.AddComponent<SpriteRenderer>();
        renderer.sortingLayerID = sortingLayerId;
        renderer.sortingOrder = sortingOrder + order;

        return renderer;
    }

    // A kép arányosan akkora lesz, hogy a hosszabbik oldala size legyen.
    protected static void Fit(SpriteRenderer renderer, Sprite sprite, float size)
    {
        renderer.sprite = sprite;

        if (sprite != null)
        {
            float scale = size / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
            renderer.transform.localScale = new Vector3(scale, scale, 1f);
        }
    }

    protected TMP_Text CreateText(string name, float x, float y, float textWidth, float textHeight, float fontSize, TextAlignmentOptions alignment, FontStyles style)
    {
        GameObject textObject = new GameObject(name);
        textObject.transform.SetParent(root.transform, false);
        textObject.transform.localPosition = new Vector3(x, y, 0f);

        TextMeshPro text = textObject.AddComponent<TextMeshPro>();
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = LabelColor;
        text.alignment = alignment;
        text.rectTransform.sizeDelta = new Vector2(textWidth, textHeight);
        text.sortingLayerID = sortingLayerId;
        text.sortingOrder = sortingOrder + 5;

        // Balra zárt szövegnél x a bal, jobbra zártnál a jobb széle.
        float pivotX = alignment == TextAlignmentOptions.MidlineLeft ? 0f : alignment == TextAlignmentOptions.MidlineRight ? 1f : 0.5f;
        text.rectTransform.pivot = new Vector2(pivotX, 0.5f);

        return text;
    }

    private static Sprite GetWhiteSprite()
    {
        if (whiteSprite == null)
        {
            Texture2D texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();

            whiteSprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        }

        return whiteSprite;
    }
}
