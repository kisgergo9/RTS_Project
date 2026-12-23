using TMPro;
using UnityEngine;

// Kis sáv a központi épület alatt: gyártás közben mutatja a készülő tételt, ha az ablak nincs nyitva.
public class CentralProgressPanel : WorldPanel
{
    private const float Width = 2.4f;
    private const float Height = 0.55f;
    private const float BarWidth = Width - 0.3f;
    private const float BarHeight = 0.08f;

    private readonly TMP_Text statusText;
    private readonly SpriteRenderer barFill;

    public CentralProgressPanel(Transform parent, int sortingLayerId, int sortingOrder)
        : base(parent, Width, Height, sortingLayerId, sortingOrder)
    {
        statusText = CreateText("Status", 0f, 0.07f, BarWidth, 0.2f, 1.4f, TextAlignmentOptions.Center, FontStyles.Normal);
        CreateBox("BarBack", 0f, -0.14f, BarWidth, BarHeight, BarBackColor, 2);
        barFill = CreateBox("BarFill", 0f, -0.14f, 0f, BarHeight, ProgressColor, 3);

        root.SetActive(false);
    }

    public void SetStatus(string text, float progress)
    {
        SetText(statusText, text);
        SetBarFill(barFill, BarWidth, progress);
    }
}
