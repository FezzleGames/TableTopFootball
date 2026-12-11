using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Gives an existing TextMeshPro text the pixel-font look. The TMP text
// stays where it is (other scripts still write to it) but is made
// invisible, and a pixel-font copy is drawn over it whenever it changes.
[DisallowMultipleComponent]
public class RetroText : MonoBehaviour
{
    private static readonly Regex Tags = new Regex("<[^>]*>");

    private TMP_Text source;
    private PixelText pixel;
    private Color top;
    private Color bottom;
    private bool centreInParent;

    // What it was last drawn from, to spot changes
    private string lastText;
    private Vector2 lastArea;
    private float lastFontSize = -1f;

    // centreInParent: draw the text in the middle of the panel or button
    // it sits in, rather than where the TMP text's alignment puts it
    public static RetroText Apply(
        TMP_Text text,
        Color top,
        Color bottom,
        bool centreInParent)
    {
        if (text == null)
            return null;

        RetroText retro = text.GetComponent<RetroText>();

        if (retro == null)
            retro = text.gameObject.AddComponent<RetroText>();

        retro.Init(text, top, bottom, centreInParent);

        return retro;
    }

    void Init(TMP_Text text, Color newTop, Color newBottom, bool centre)
    {
        source = text;
        top = newTop;
        bottom = newBottom;
        centreInParent = centre;

        if (pixel == null)
            pixel = PixelText.Create("Pixel Text", transform);

        // Outlines and shadows on the old text would still show
        foreach (BaseMeshEffect effect in GetComponents<BaseMeshEffect>())
            effect.enabled = false;

        source.alpha = 0f;

        // Redrawn in LateUpdate
        lastText = null;
    }

    void LateUpdate()
    {
        if (source == null || pixel == null)
            return;

        // Another script may have set the colour back
        if (source.alpha > 0f)
            source.alpha = 0f;

        Vector2 area = Area().rect.size;

        if (source.text == lastText &&
            area == lastArea &&
            Mathf.Approximately(source.fontSize, lastFontSize))
        {
            return;
        }

        Refresh();
    }

    RectTransform Area()
    {
        if (centreInParent &&
            transform.parent is RectTransform parent)
        {
            return parent;
        }

        return source.rectTransform;
    }

    void Refresh()
    {
        RectTransform area = Area();

        lastText = source.text;
        lastFontSize = source.fontSize;
        lastArea = area.rect.size;

        string clean =
            Tags.Replace(source.text ?? "", "")
            .Replace("\r", "")
            .ToUpperInvariant();

        if (clean.Trim().Length == 0)
        {
            pixel.Set("", top, bottom, 1, 1, RetroStyle.Shadow);
            return;
        }

        float align =
            centreInParent
            ? 0.5f
            : AlignOf(source.horizontalAlignment);

        // About as big as the letters it replaces...
        int size = Mathf.Clamp(
            Mathf.RoundToInt(source.fontSize / 9f), 2, 12);

        // ...but shrunk until it fits
        Vector2Int font = PixelFont.Measure(clean, 1);

        float maxWidth;
        float maxHeight;

        if (centreInParent)
        {
            maxWidth = area.rect.width - 16f;
            maxHeight = area.rect.height - 6f;
        }
        else
        {
            maxWidth = source.rectTransform.rect.width;

            if (transform.parent is RectTransform parent)
                maxWidth = Mathf.Max(maxWidth, parent.rect.width - 16f);

            maxHeight = float.MaxValue;
        }

        while (size > 1 &&
               (font.x * size > maxWidth || font.y * size > maxHeight))
        {
            size--;
        }

        pixel.Set(clean, top, bottom, size, 1, RetroStyle.Shadow, false, align);

        // Where the text goes, in this object's own space: the middle
        // of its left, centre or right edge
        Vector2 anchor;

        if (centreInParent)
        {
            Vector3 middle = area.TransformPoint(area.rect.center);
            anchor = source.rectTransform.InverseTransformPoint(middle);
        }
        else
        {
            // Exactly where TextMeshPro would have drawn it
            source.ForceMeshUpdate();
            Bounds bounds = source.textBounds;

            float x =
                align < 0.25f ? bounds.min.x :
                align > 0.75f ? bounds.max.x :
                bounds.center.x;

            anchor = new Vector2(x, bounds.center.y);
        }

        Vector2 pixelSize = pixel.Size;

        // Corner on a whole pixel keeps the letters sharp
        Vector2 corner = new Vector2(
            Mathf.Round(anchor.x - pixelSize.x * align),
            Mathf.Round(anchor.y - pixelSize.y * 0.5f));

        RectTransform rect = pixel.Rect;
        rect.anchorMin = source.rectTransform.pivot;
        rect.anchorMax = source.rectTransform.pivot;
        rect.pivot = Vector2.zero;
        rect.anchoredPosition = corner;
    }

    static float AlignOf(HorizontalAlignmentOptions alignment)
    {
        switch (alignment)
        {
            case HorizontalAlignmentOptions.Right:
                return 1f;

            case HorizontalAlignmentOptions.Center:
            case HorizontalAlignmentOptions.Geometry:
                return 0.5f;

            default:
                return 0f;
        }
    }
}
