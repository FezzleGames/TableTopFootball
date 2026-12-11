using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The 80s look: the colour palette, the in-game panels restyled as flat
// boxes with chunky borders and pixel-font text, and the textures for
// the old-TV screen effect (scanlines and a dark vignette).
public static class RetroStyle
{
    public static readonly Color Navy = new Color(0.04f, 0.04f, 0.18f, 1f);
    public static readonly Color Yellow = new Color(1f, 0.86f, 0.1f, 1f);
    public static readonly Color Orange = new Color(1f, 0.45f, 0.06f, 1f);
    public static readonly Color Red = new Color(0.86f, 0.08f, 0.1f, 1f);
    public static readonly Color Cyan = new Color(0.25f, 0.95f, 1f, 1f);
    public static readonly Color Green = new Color(0.25f, 1f, 0.35f, 1f);
    public static readonly Color White = new Color(0.96f, 0.96f, 0.96f, 1f);
    public static readonly Color Grey = new Color(0.5f, 0.5f, 0.58f, 1f);
    public static readonly Color Shadow = new Color(0f, 0f, 0f, 0.9f);
    public static readonly Color Clear = new Color(0f, 0f, 0f, 0f);

    // Near-black, for outlines round big titles
    public static readonly Color Ink = new Color(0.02f, 0.02f, 0.1f, 1f);

    // Team colours that read well as text on dark blue
    public static readonly Color RedTeam = new Color(1f, 0.3f, 0.3f, 1f);
    public static readonly Color BlueTeam = new Color(0.35f, 0.62f, 1f, 1f);

    // The rainbow stripes on the title screen
    public static readonly Color[] Stripes = { Red, Orange, Yellow, Green, Cyan };

    // The colour of the club playing on that side, made readable as text
    public static Color TeamColour(TeamTagging.Team team)
    {
        return Clubs.TextColour(team);
    }

    // ---------------- Pixel art ----------------

    // The edge round kit icons: light, so dark kits show up on the panels
    public static readonly Color KitEdge = new Color(0.7f, 0.7f, 0.78f, 1f);

    // A little kit - shirt (with its sleeves and pattern), shorts and
    // socks - one pixel per texel with a light outline. Show it scaled up.
    public static Texture2D KitIcon(Kit kit)
    {
        // S shirt, L sleeve, P shorts, K socks
        string[] shape =
        {
            "...SS..SS...",
            ".LLSSSSSSLL.",
            "LLLSSSSSSLLL",
            "LL.SSSSSS.LL",
            "...SSSSSS...",
            "...SSSSSS...",
            "...SSSSSS...",
            "...PPPPPP...",
            "...PPPPPP...",
            "...PP..PP...",
            "...KK..KK...",
            "...KK..KK..."
        };

        return PixelArt(shape, (c, x, y) =>
        {
            switch (c)
            {
                case 'S': return ShirtPixel(kit, x, y, false);
                case 'L': return ShirtPixel(kit, x, y, true);
                case 'P': return kit.shorts;
                case 'K': return kit.socks;
                default: return Clear;
            }
        }, KitEdge);
    }

    // The shirt's colour at one pixel of the kit icon
    static Color ShirtPixel(Kit kit, int x, int y, bool sleeve)
    {
        if (sleeve && kit.sleeves.HasValue)
            return kit.sleeves.Value;

        bool second;

        switch (kit.pattern)
        {
            // Two thin stripes either side of a wide middle one
            case KitPattern.Stripes: second = !sleeve && (x == 4 || x == 7); break;
            case KitPattern.Hoops: second = y % 2 == 1; break;
            case KitPattern.Halves: second = x >= 6; break;
            default: second = false; break;
        }

        return second ? kit.second : kit.shirt;
    }

    // Five stars, the first few lit: a club's rating. onBright: for the
    // chosen menu row, whose yellow bar would swallow gold stars
    public static Texture2D StarsIcon(int stars, bool onBright = false)
    {
        string[] star =
        {
            "...#...",
            "..###..",
            "#######",
            ".#####.",
            "..###..",
            ".##.##.",
            "##...##"
        };

        const int count = 5;
        const int gap = 1;

        string[] shape = new string[star.Length];

        for (int y = 0; y < star.Length; y++)
        {
            System.Text.StringBuilder line = new System.Text.StringBuilder();

            for (int i = 0; i < count; i++)
            {
                if (i > 0)
                    line.Append('.', gap);

                // Lit stars are drawn with '#', the rest with 'o'
                line.Append(i < stars ? star[y] : star[y].Replace('#', 'o'));
            }

            shape[y] = line.ToString();
        }

        Color lit = onBright ? Navy : Yellow;

        Color dim =
            onBright
            ? new Color(0.62f, 0.46f, 0.06f, 1f)
            : new Color(0.28f, 0.28f, 0.36f, 1f);

        return PixelArt(shape, (c, x, y) =>
            c == '#' ? lit :
            c == 'o' ? dim :
            Clear);
    }

    // Turns rows of characters (top row first) into a crisp texture, with
    // a one-pixel outline (Ink unless given) round everything drawn
    static Texture2D PixelArt(
        string[] shape,
        System.Func<char, int, int, Color> colourOf,
        Color? outline = null)
    {
        int rows = shape.Length;
        int columns = 0;

        foreach (string row in shape)
            columns = Mathf.Max(columns, row.Length);

        int width = columns + 2;
        int height = rows + 2;

        Color32[] pixels = new Color32[width * height];

        // The picture, one pixel in from each edge (texture rows go up)
        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < shape[y].Length; x++)
            {
                Color colour = colourOf(shape[y][x], x, y);

                if (colour.a > 0f)
                    pixels[(height - 2 - y) * width + x + 1] = colour;
            }
        }

        // The outline: every empty pixel next to a drawn one
        Color32[] outlined = (Color32[])pixels.Clone();
        Color32 ink = outline ?? Ink;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (pixels[y * width + x].a > 0)
                    continue;

                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx;
                        int ny = y + dy;

                        if (nx >= 0 && nx < width && ny >= 0 && ny < height &&
                            pixels[ny * width + nx].a > 0)
                        {
                            outlined[y * width + x] = ink;
                        }
                    }
                }
            }
        }

        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            name = "Pixel Art",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        texture.SetPixels32(outlined);
        texture.Apply(false);

        return texture;
    }

    // A little darker, for the bottom of a letter's colour fade
    public static Color Darker(Color colour, float amount = 0.25f)
    {
        Color darker = Color.Lerp(colour, Color.black, amount);
        darker.a = colour.a;
        return darker;
    }

    public static Color WithAlpha(Color colour, float alpha)
    {
        colour.a = alpha;
        return colour;
    }

    // ---------------- The in-game HUD ----------------

    // Restyles the scene's HUD: flat dark panels with yellow borders,
    // red buttons, and every TextMeshPro text in the pixel font
    public static void ApplyToHud(Canvas canvas)
    {
        if (canvas == null)
            return;

        foreach (Image image in canvas.GetComponentsInChildren<Image>(true))
        {
            // Borders this script has already added
            if (image.name.StartsWith("Border "))
                continue;

            Button button = image.GetComponent<Button>();

            if (button != null)
                StyleButton(image, button);
            else
                StylePanel(image);
        }

        foreach (TMP_Text text in canvas.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text.GetComponent<RetroText>() != null)
                continue;

            Color colour = HudTextColour(text.name);

            RetroText.Apply(
                text,
                colour,
                Darker(colour),
                IsOnlyTextInPanel(text));
        }
    }

    static void StylePanel(Image image)
    {
        bool banner = image.name == "RestartPanel";
        bool clock = image.name.Contains("Clock");

        image.sprite = null;
        image.type = Image.Type.Simple;

        // Must stay solid: the Outline is drawn underneath it
        image.color = clock ? Color.black : Navy;

        Outline border = image.GetComponent<Outline>();

        if (border == null)
            border = image.gameObject.AddComponent<Outline>();

        border.effectColor = Yellow;
        border.effectDistance = banner ? new Vector2(6f, 6f) : new Vector2(4f, 4f);
        border.useGraphicAlpha = true;
    }

    static void StyleButton(Image image, Button button)
    {
        image.sprite = null;
        image.type = Image.Type.Simple;

        // White, so the button's tint colours come out exactly
        image.color = Color.white;

        ColorBlock colours = button.colors;
        colours.normalColor = Red;
        colours.highlightedColor = Orange;
        colours.pressedColor = Darker(Red, 0.35f);
        colours.selectedColor = Red;
        colours.disabledColor = Grey;
        colours.colorMultiplier = 1f;
        colours.fadeDuration = 0.05f;

        button.colors = colours;
        button.transition = Selectable.Transition.ColorTint;
        button.targetGraphic = image;

        // An Outline would be tinted along with the button, so the
        // border is made of separate bars instead
        Outline outline = image.GetComponent<Outline>();

        if (outline != null)
            outline.enabled = false;

        RectTransform rect = image.rectTransform;

        if (rect.Find("Border Top") == null)
        {
            float width = rect.rect.height < 40f ? 2f : 3f;
            AddBorder(rect, Yellow, width, 0f);
        }
    }

    static Color HudTextColour(string name)
    {
        switch (name)
        {
            case "ScoreboardText":
            case "RestartText":
            case "TacticsTitleText":
                return Yellow;

            case "MatchClockText":
                return Green;

            case "PossessionText":
            case "CurrentFormationText":
                return Cyan;

            default:
                return White;
        }
    }

    // A text that is the only one in its panel or button is drawn in
    // the middle of it
    static bool IsOnlyTextInPanel(TMP_Text text)
    {
        Transform parent = text.transform.parent;

        if (parent == null || parent.GetComponent<Graphic>() == null)
            return false;

        int count = 0;

        foreach (Transform child in parent)
        {
            if (child.GetComponent<TMP_Text>() != null)
                count++;
        }

        return count == 1;
    }

    // ---------------- Shared building blocks ----------------

    // A solid border just inside a rectangle, made of four thin bars.
    // Unlike an Outline it works on see-through panels and on buttons
    // that change colour. inset moves it further in from the edge.
    public static void AddBorder(
        RectTransform target,
        Color colour,
        float width,
        float inset)
    {
        Edge(target, "Border Top", new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0.5f, 1f), new Vector2(-2f * inset, width),
            new Vector2(0f, -inset), colour);

        Edge(target, "Border Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f),
            new Vector2(0.5f, 0f), new Vector2(-2f * inset, width),
            new Vector2(0f, inset), colour);

        Edge(target, "Border Left", new Vector2(0f, 0f), new Vector2(0f, 1f),
            new Vector2(0f, 0.5f), new Vector2(width, -2f * inset),
            new Vector2(inset, 0f), colour);

        Edge(target, "Border Right", new Vector2(1f, 0f), new Vector2(1f, 1f),
            new Vector2(1f, 0.5f), new Vector2(width, -2f * inset),
            new Vector2(-inset, 0f), colour);
    }

    static void Edge(
        RectTransform target,
        string name,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 size,
        Vector2 position,
        Color colour)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.layer = target.gameObject.layer;

        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(target, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;

        Image image = go.GetComponent<Image>();
        image.color = colour;
        image.raycastTarget = false;
    }

    // ---------------- Old-TV screen effect ----------------

    // Four rows - two clear, one dark, one half dark - repeated down
    // the screen to make scanlines
    public static Texture2D ScanlineTexture()
    {
        Texture2D texture = new Texture2D(1, 4, TextureFormat.RGBA32, false)
        {
            name = "Scanlines",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Repeat
        };

        texture.SetPixels32(new Color32[]
        {
            new Color32(0, 0, 0, 0),
            new Color32(0, 0, 0, 0),
            new Color32(0, 0, 0, 120),
            new Color32(0, 0, 0, 60)
        });

        texture.Apply(false);

        return texture;
    }

    // Clear in the middle, darker towards the corners, like a curved
    // TV screen
    public static Texture2D VignetteTexture()
    {
        const int size = 128;

        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "Vignette",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        Color32[] pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;

                // 0 in the middle, 1 in the corners
                float distance = Mathf.Sqrt(dx * dx + dy * dy) / 1.4142f;

                float darkness =
                    Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, distance)) * 0.7f;

                pixels[y * size + x] =
                    new Color32(0, 0, 0, (byte)Mathf.RoundToInt(darkness * 255f));
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false);

        return texture;
    }
}
