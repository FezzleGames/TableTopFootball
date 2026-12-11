using System.Collections.Generic;
using UnityEngine;

// A small built-in 5x7 pixel font, drawn straight into textures. This is
// what gives the game its 80s look - no font files needed.
public static class PixelFont
{
    public const int GlyphWidth = 5;
    public const int GlyphHeight = 7;
    public const int CellWidth = GlyphWidth + 1;
    public const int LineHeight = GlyphHeight + 2;

    // The eight pixels around a pixel, for outlines
    private static readonly Vector2Int[] Around =
    {
        new Vector2Int(-1, -1), new Vector2Int(0, -1), new Vector2Int(1, -1),
        new Vector2Int(-1, 0), new Vector2Int(1, 0),
        new Vector2Int(-1, 1), new Vector2Int(0, 1), new Vector2Int(1, 1)
    };

    private static Dictionary<char, byte[]> glyphs;

    // Size in font pixels of some text. shadow is the depth of the drop
    // shadow (0 for none). Bold letters are a pixel wider, and an outline
    // adds a pixel all round.
    public static Vector2Int Measure(
        string text,
        int shadow = 0,
        bool bold = false,
        bool outline = false)
    {
        string[] lines = Lines(text);
        shadow = Mathf.Max(0, shadow);

        int border = outline ? 2 : 0;

        return new Vector2Int(
            Mathf.Max(1, Longest(lines) * Cell(bold) - 1 + shadow + border),
            Mathf.Max(1, lines.Length * LineHeight - 2 + shadow + border));
    }

    // Draws text (\n for new lines) into a new texture, in capitals.
    //   top / bottom - each letter fades from one colour to the other
    //   shadow       - depth of the drop shadow, down and to the right
    //   bold         - thicker letters, for titles
    //   outline      - a border round every letter (leave clear for none)
    //   align        - for lines of different lengths: 0 left, 0.5 centre, 1 right
    public static Texture2D Render(
        string text,
        Color top,
        Color bottom,
        int shadow,
        Color shadowColour,
        bool bold = false,
        Color outline = default,
        float align = 0f)
    {
        if (glyphs == null)
            Load();

        bool outlined = outline.a > 0f;
        int pad = outlined ? 1 : 0;

        string[] lines = Lines(text);
        Vector2Int size = Measure(text, shadow, bold, outlined);
        int longest = Longest(lines);

        Color32[] pixels = new Color32[size.x * size.y];

        // Deepest first, so a deep shadow looks solid, like a block.
        // The shadow of outlined text includes the outline.
        for (int depth = Mathf.Max(0, shadow); depth >= 1; depth--)
        {
            int at = pad + depth;

            Draw(lines, longest, pixels, size, at, at,
                shadowColour, shadowColour, bold, align);

            if (!outlined)
                continue;

            foreach (Vector2Int step in Around)
            {
                Draw(lines, longest, pixels, size, at + step.x, at + step.y,
                    shadowColour, shadowColour, bold, align);
            }
        }

        if (outlined)
        {
            foreach (Vector2Int step in Around)
            {
                Draw(lines, longest, pixels, size, pad + step.x, pad + step.y,
                    outline, outline, bold, align);
            }
        }

        Draw(lines, longest, pixels, size, pad, pad, top, bottom, bold, align);

        Texture2D texture = new Texture2D(size.x, size.y, TextureFormat.RGBA32, false)
        {
            name = "Pixel Text",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        texture.SetPixels32(pixels);
        texture.Apply(false);

        return texture;
    }

    static string[] Lines(string text)
    {
        return (text ?? "")
            .Replace("\r", "")
            .ToUpperInvariant()
            .Split('\n');
    }

    static int Longest(string[] lines)
    {
        int longest = 1;

        foreach (string line in lines)
            longest = Mathf.Max(longest, line.Length);

        return longest;
    }

    static int Cell(bool bold)
    {
        return bold ? CellWidth + 1 : CellWidth;
    }

    static bool Lit(byte row, int x)
    {
        return x >= 0 &&
               x < GlyphWidth &&
               (row & (1 << (GlyphWidth - 1 - x))) != 0;
    }

    static void Draw(
        string[] lines,
        int longest,
        Color32[] pixels,
        Vector2Int size,
        int offsetRight,
        int offsetDown,
        Color top,
        Color bottom,
        bool bold,
        float align)
    {
        int cell = Cell(bold);
        int width = bold ? GlyphWidth + 1 : GlyphWidth;

        for (int l = 0; l < lines.Length; l++)
        {
            string line = lines[l];

            // Shorter lines move along for centred or right-aligned text
            int indent = Mathf.RoundToInt(
                (longest - line.Length) * cell * Mathf.Clamp01(align));

            for (int c = 0; c < line.Length; c++)
            {
                if (!glyphs.TryGetValue(line[c], out byte[] rows))
                    continue;

                for (int r = 0; r < GlyphHeight; r++)
                {
                    Color32 colour = Color.Lerp(
                        top, bottom, r / (float)(GlyphHeight - 1));

                    for (int x = 0; x < width; x++)
                    {
                        // Bold: each pixel is doubled to the right
                        bool lit =
                            Lit(rows[r], x) ||
                            (bold && Lit(rows[r], x - 1));

                        if (!lit)
                            continue;

                        int px = indent + c * cell + x + offsetRight;
                        int fromTop = l * LineHeight + r + offsetDown;
                        int py = size.y - 1 - fromTop;

                        if (px < 0 || px >= size.x || py < 0 || py >= size.y)
                            continue;

                        pixels[py * size.x + px] = colour;
                    }
                }
            }
        }
    }

    // Whether one pixel of a letter is lit: x across from the left, y down
    // from the top, both from 0. Letters it doesn't have are blank.
    public static bool IsLit(char c, int x, int y)
    {
        if (glyphs == null)
            Load();

        if (x < 0 || x >= GlyphWidth || y < 0 || y >= GlyphHeight)
            return false;

        if (!glyphs.TryGetValue(char.ToUpperInvariant(c), out byte[] rows))
            return false;

        return (rows[y] & (1 << (GlyphWidth - 1 - x))) != 0;
    }

    static void Load()
    {
        glyphs = new Dictionary<char, byte[]>();

        for (int i = 0; i + GlyphHeight < Data.Length; i += GlyphHeight + 1)
        {
            byte[] rows = new byte[GlyphHeight];

            for (int r = 0; r < GlyphHeight; r++)
            {
                string pattern = Data[i + 1 + r];

                for (int x = 0; x < GlyphWidth && x < pattern.Length; x++)
                {
                    if (pattern[x] == '#')
                        rows[r] |= (byte)(1 << (GlyphWidth - 1 - x));
                }
            }

            glyphs[Data[i][0]] = rows;
        }
    }

    // Each character, then its 7 rows ('#' = lit)
    private static readonly string[] Data =
    {
        "A", ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#",
        "B", "####.", "#...#", "#...#", "####.", "#...#", "#...#", "####.",
        "C", ".###.", "#...#", "#....", "#....", "#....", "#...#", ".###.",
        "D", "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####.",
        "E", "#####", "#....", "#....", "####.", "#....", "#....", "#####",
        "F", "#####", "#....", "#....", "####.", "#....", "#....", "#....",
        "G", ".###.", "#...#", "#....", "#.###", "#...#", "#...#", ".####",
        "H", "#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#",
        "I", ".###.", "..#..", "..#..", "..#..", "..#..", "..#..", ".###.",
        "J", "..###", "...#.", "...#.", "...#.", "...#.", "#..#.", ".##..",
        "K", "#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#",
        "L", "#....", "#....", "#....", "#....", "#....", "#....", "#####",
        "M", "#...#", "##.##", "#.#.#", "#.#.#", "#...#", "#...#", "#...#",
        "N", "#...#", "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#",
        "O", ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###.",
        "P", "####.", "#...#", "#...#", "####.", "#....", "#....", "#....",
        "Q", ".###.", "#...#", "#...#", "#...#", "#.#.#", "#..#.", ".##.#",
        "R", "####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#",
        "S", ".####", "#....", "#....", ".###.", "....#", "....#", "####.",
        "T", "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#..",
        "U", "#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###.",
        "V", "#...#", "#...#", "#...#", "#...#", "#...#", ".#.#.", "..#..",
        "W", "#...#", "#...#", "#...#", "#.#.#", "#.#.#", "#.#.#", ".#.#.",
        "X", "#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#",
        "Y", "#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#..",
        "Z", "#####", "....#", "...#.", "..#..", ".#...", "#....", "#####",
        "0", ".###.", "#...#", "#..##", "#.#.#", "##..#", "#...#", ".###.",
        "1", "..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###.",
        "2", ".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####",
        "3", "#####", "...#.", "..#..", "...#.", "....#", "#...#", ".###.",
        "4", "...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#.",
        "5", "#####", "#....", "####.", "....#", "....#", "#...#", ".###.",
        "6", "..##.", ".#...", "#....", "####.", "#...#", "#...#", ".###.",
        "7", "#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#...",
        "8", ".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###.",
        "9", ".###.", "#...#", "#...#", ".####", "....#", "...#.", ".##..",
        ".", ".....", ".....", ".....", ".....", ".....", ".##..", ".##..",
        ",", ".....", ".....", ".....", ".....", ".##..", "..#..", ".#...",
        ":", ".....", ".##..", ".##..", ".....", ".##..", ".##..", ".....",
        "!", "..#..", "..#..", "..#..", "..#..", "..#..", ".....", "..#..",
        "?", ".###.", "#...#", "....#", "...#.", "..#..", ".....", "..#..",
        "-", ".....", ".....", ".....", "#####", ".....", ".....", ".....",
        "+", ".....", "..#..", "..#..", "#####", "..#..", "..#..", ".....",
        "'", "..#..", "..#..", ".#...", ".....", ".....", ".....", ".....",
        "\"", ".#.#.", ".#.#.", ".#.#.", ".....", ".....", ".....", ".....",
        "(", "...#.", "..#..", ".#...", ".#...", ".#...", "..#..", "...#.",
        ")", ".#...", "..#..", "...#.", "...#.", "...#.", "..#..", ".#...",
        "/", ".....", "....#", "...#.", "..#..", ".#...", "#....", ".....",
        ">", ".#...", "..#..", "...#.", "....#", "...#.", "..#..", ".#...",
        "<", "...#.", "..#..", ".#...", "#....", ".#...", "..#..", "...#.",
        "=", ".....", ".....", "#####", ".....", "#####", ".....", ".....",
        "%", "##...", "##..#", "...#.", "..#..", ".#...", "#..##", "...##",
        "&", ".##..", "#..#.", "#.#..", ".#...", "#.#.#", "#..#.", ".##.#",
        "_", ".....", ".....", ".....", ".....", ".....", ".....", "#####",
        "#", ".#.#.", ".#.#.", "#####", ".#.#.", "#####", ".#.#.", ".#.#.",
        "*", ".....", "..#..", "#.#.#", ".###.", "#.#.#", "..#..", ".....",
        "[", ".###.", ".#...", ".#...", ".#...", ".#...", ".#...", ".###.",
        "]", ".###.", "...#.", "...#.", "...#.", "...#.", "...#.", ".###.",
        "£", "..##.", ".#..#", ".#...", "###..", ".#...", ".#...", "#####",
    };
}
