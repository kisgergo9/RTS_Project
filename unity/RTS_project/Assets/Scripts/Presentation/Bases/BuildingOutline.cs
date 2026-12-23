using UnityEngine;

// Fehér körvonal egy épület képe körül: a sprite kicsit felnagyított, egyszínű másolata mögötte.
public class BuildingOutline
{
    private static readonly Color OutlineColor = new Color32(255, 255, 255, 130);
    private const float OutlineScale = 1.06f;

    private readonly SpriteRenderer renderer;

    public bool Visible
    {
        set { renderer.enabled = value; }
    }

    public BuildingOutline(SpriteRenderer source)
    {
        Material material = new Material(Shader.Find("RTS/WhiteSilhouette"));
        material.color = OutlineColor;

        GameObject outlineObject = new GameObject("Outline");
        outlineObject.transform.SetParent(source.transform, false);
        outlineObject.transform.localScale = new Vector3(OutlineScale, OutlineScale, 1f);

        renderer = outlineObject.AddComponent<SpriteRenderer>();
        renderer.material = material;
        renderer.sortingLayerID = source.sortingLayerID;
        renderer.sortingOrder = source.sortingOrder - 1;
        renderer.enabled = false;

        SetSprite(source.sprite);
    }

    public void SetSprite(Sprite sprite)
    {
        renderer.sprite = sprite;

        // A nagyítás a sprite közepe körül történjen, ne a pivot körül.
        if (sprite != null)
        {
            renderer.transform.localPosition = -sprite.bounds.center * (OutlineScale - 1f);
        }
    }
}
