using UnityEngine;
using UnityEngine.UI;

// Shows text in the built-in pixel font on the UI. The text is drawn into
// a small texture and scaled up by whole pixels, so it stays sharp and
// chunky. It's only redrawn when something about it changes.
[RequireComponent(typeof(RawImage))]
public class PixelText : MonoBehaviour
{
    private RawImage image;
    private Texture2D texture;

    private string text;
    private Color top;
    private Color bottom;
    private int shadow;
    private Color shadowColour;
    private bool bold;
    private float align;
    private Color outline;
    private int pixelSize = 1;

    public RectTransform Rect => (RectTransform)transform;

    // Width and height on screen, in canvas units
    public Vector2 Size => Rect.sizeDelta;

    public string Text => text ?? "";

    // Tints the whole text, e.g. to flash or fade it
    public Color Tint
    {
        get { Setup(); return image.color; }
        set { Setup(); image.color = value; }
    }

    // Makes a new pixel text object under parent
    public static PixelText Create(string name, Transform parent)
    {
        GameObject go = new GameObject(
            name,
            typeof(RectTransform),
            typeof(RawImage),
            typeof(PixelText));

        if (parent != null)
        {
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
        }

        PixelText pixelText = go.GetComponent<PixelText>();
        pixelText.Setup();

        return pixelText;
    }

    void Setup()
    {
        if (image != null)
            return;

        image = GetComponent<RawImage>();
        image.raycastTarget = false;

        // An empty RawImage would draw a white box
        if (texture == null)
            image.enabled = false;
    }

    // One colour, with the usual black drop shadow
    public void Set(string newText, Color colour, int size)
    {
        Set(newText, colour, colour, size, 1, RetroStyle.Shadow);
    }

    // newTop / newBottom: each letter fades from one to the other.
    // newShadow: drop shadow depth in font pixels (0 for none).
    // newBold: thicker letters. newOutline: a border round each letter.
    // newAlign: lines of different lengths - 0 left, 0.5 centre, 1 right.
    public void Set(
        string newText,
        Color newTop,
        Color newBottom,
        int size,
        int newShadow,
        Color newShadowColour,
        bool newBold = false,
        float newAlign = 0f,
        Color newOutline = default)
    {
        Setup();

        newText = newText ?? "";
        newShadow = Mathf.Max(0, newShadow);

        bool redraw =
            text == null ||
            newText != text ||
            newTop != top ||
            newBottom != bottom ||
            newShadow != shadow ||
            newShadowColour != shadowColour ||
            newBold != bold ||
            newOutline != outline ||
            !Mathf.Approximately(newAlign, align);

        text = newText;
        top = newTop;
        bottom = newBottom;
        shadow = newShadow;
        shadowColour = newShadowColour;
        bold = newBold;
        outline = newOutline;
        align = newAlign;
        pixelSize = Mathf.Max(1, size);

        if (redraw)
        {
            if (texture != null)
                Destroy(texture);

            texture =
                text.Trim().Length > 0
                ? PixelFont.Render(text, top, bottom, shadow, shadowColour, bold, outline, align)
                : null;

            image.texture = texture;
            image.enabled = texture != null;
        }

        UpdateSize();
    }

    // Changes how big it is without redrawing
    public void SetPixelSize(int size)
    {
        pixelSize = Mathf.Max(1, size);
        UpdateSize();
    }

    void UpdateSize()
    {
        Rect.sizeDelta =
            texture != null
            ? new Vector2(texture.width, texture.height) * pixelSize
            : Vector2.zero;
    }

    void OnDestroy()
    {
        if (texture != null)
            Destroy(texture);
    }
}
