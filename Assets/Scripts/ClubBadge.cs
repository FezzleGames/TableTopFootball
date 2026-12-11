using UnityEngine;

// Draws a club's badge as crisp pixel art (see Badge in Clubs.cs): its
// shape, filled in the home shirt's colours - striped, hooped or halved to
// match, or with the sleeve colour down both sides - an emblem in the
// middle, and a ribbon carrying the club's code. Every badge is an
// original design made from the club's own colours.
public static class ClubBadge
{
    // The badge's size in pixels, before its one-pixel outline. An odd
    // width, so emblems and codes (odd widths too) sit dead centre.
    public const int Width = 33;
    public const int Height = 38;

    private static readonly Color Gold = new Color(1f, 0.8f, 0.16f, 1f);
    private static readonly Color White = new Color(0.96f, 0.96f, 0.96f, 1f);

    // Emblems: '#' in the emblem colour, 'W' white, 'K' black
    private static readonly string[] Star =
    {
        ".....#.....",
        ".....#.....",
        "....###....",
        "....###....",
        "###########",
        ".#########.",
        "..#######..",
        "...#####...",
        "..###.###..",
        "..##...##..",
        ".#.......#."
    };

    private static readonly string[] Stars =
    {
        ".....#.....",
        "....###....",
        "...#####...",
        "....###....",
        "....#.#....",
        "...........",
        "..#.....#..",
        ".###...###.",
        "#####.#####",
        ".###...###.",
        ".#.#...#.#."
    };

    private static readonly string[] Ball =
    {
        "...KKKKK...",
        "..KWWWWWK..",
        ".KWWKKKWWK.",
        "KWWWKKKWWWK",
        "KWKWWKWWKWK",
        "KWWKWWWKWWK",
        "KWWWWKWWWWK",
        "KWKWWKWWKWK",
        ".KWWKKKWWK.",
        "..KWWWWWK..",
        "...KKKKK..."
    };

    private static readonly string[] Crown =
    {
        "#....#....#",
        "##...#...##",
        "##..###..##",
        "###.###.###",
        "###########",
        "###########",
        ".#########."
    };

    private static readonly string[] Tower =
    {
        "#.#.#.#.#",
        "#########",
        ".#######.",
        ".###.###.",
        ".###.###.",
        ".#######.",
        ".#######.",
        ".##...##.",
        ".##...##.",
        ".##...##.",
        "#########"
    };

    private static readonly string[] Anchor =
    {
        "....###....",
        "....#.#....",
        "....###....",
        ".....#.....",
        "..#######..",
        ".....#.....",
        ".....#.....",
        "#....#....#",
        "##...#...##",
        ".##..#..##.",
        "..#######.."
    };

    private static readonly string[] Bolt =
    {
        ".....####",
        "....####.",
        "...####..",
        "..####...",
        ".#######.",
        "....###..",
        "...###...",
        "..###....",
        "..##.....",
        ".##......",
        ".#......."
    };

    private static readonly string[] Sun =
    {
        ".....#.....",
        ".#...#...#.",
        "..#.....#..",
        "....###....",
        "...#####...",
        "##.#####.##",
        "...#####...",
        "....###....",
        "..#.....#..",
        ".#...#...#.",
        ".....#....."
    };

    public static Texture2D Render(Club club)
    {
        Badge badge = club.badge;
        Kit kit = club.home;

        // ---- Colours, all from the home kit ----
        Color field = kit.shirt;
        Color accent = Accent(kit);
        Color trim = Contrasting(new[] { Gold, White }, field, accent);
        Color ribbonText = Luminance(accent) > 0.5f ? RetroStyle.Ink : White;

        // ---- Where things go, for this shape ----
        int emblemY = badge.shape == BadgeShape.Round ? 12 : 11;
        int ribbonTop = badge.shape == BadgeShape.Diamond ? 19 : 21;

        // A dark line, a row of space, the code, a row of space, a dark line
        const int ribbonRows = PixelFont.GlyphHeight + 4;

        int width = Width + 2;
        int height = Height + 2;

        bool[] inside = new bool[width * height];
        Color[] pixels = new Color[width * height];

        // The shape, filled with the shirt's pattern
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                if (!Inside(badge.shape, x + 0.5f, y + 0.5f))
                    continue;

                int i = Index(x, y, width, height);
                inside[i] = true;
                pixels[i] = FieldColour(kit, x + 0.5f, y + 0.5f);
            }
        }

        // The ribbon with the code, dark lines along its top and bottom
        for (int y = ribbonTop; y < ribbonTop + ribbonRows; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                int i = Index(x, y, width, height);

                if (!inside[i])
                    continue;

                bool edge = y == ribbonTop || y == ribbonTop + ribbonRows - 1;
                pixels[i] = edge ? RetroStyle.Ink : accent;
            }
        }

        string code = club.code;
        int textLeft = Width / 2 - (code.Length * PixelFont.CellWidth - 1) / 2;

        for (int c = 0; c < code.Length; c++)
        {
            for (int gy = 0; gy < PixelFont.GlyphHeight; gy++)
            {
                for (int gx = 0; gx < PixelFont.GlyphWidth; gx++)
                {
                    if (!PixelFont.IsLit(code[c], gx, gy))
                        continue;

                    int x = textLeft + c * PixelFont.CellWidth + gx;
                    int i = Index(x, ribbonTop + 2 + gy, width, height);

                    if (i >= 0 && inside[i])
                        pixels[i] = ribbonText;
                }
            }
        }

        // The emblem, outlined so it stands out from stripes
        DrawEmblem(EmblemArt(badge.emblem), Width / 2, emblemY, trim, inside, pixels, width, height);

        // A rim of the trim colour just inside the edge, and a dark
        // outline round the outside
        Color[] finished = (Color[])pixels.Clone();

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int i = y * width + x;

                if (inside[i])
                {
                    if (!In(inside, x - 1, y, width, height) || !In(inside, x + 1, y, width, height) ||
                        !In(inside, x, y - 1, width, height) || !In(inside, x, y + 1, width, height))
                    {
                        finished[i] = trim;
                    }
                }
                else if (Touches(inside, x, y, width, height))
                {
                    finished[i] = RetroStyle.Ink;
                }
            }
        }

        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            name = "Badge " + club.code,
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        texture.SetPixels(finished);
        texture.Apply(false);

        return texture;
    }

    // ---------------- Shapes ----------------

    // Whether a point (pixel centre, y down from the top) is inside the shape
    static bool Inside(BadgeShape shape, float px, float py)
    {
        float cx = Width / 2f;
        float dx = Mathf.Abs(px - cx);

        switch (shape)
        {
            // Straight sides, then curving in to a point at the bottom
            case BadgeShape.Shield:
            {
                if (py < 1f || py > 37f)
                    return false;

                if (py <= 21f)
                    return dx <= 15f;

                float t = (py - 21f) / 16f;
                return dx <= 15f * Mathf.Cos(t * Mathf.PI * 0.5f);
            }

            case BadgeShape.Round:
            {
                float dy = py - 19f;
                return dx * dx + dy * dy <= 15.5f * 15.5f;
            }

            // Rounded top corners, round bottom
            case BadgeShape.Crest:
            {
                if (py < 1f || dx > 15f)
                    return false;

                if (py < 6f && dx > 10f)
                {
                    float cornerX = dx - 10f;
                    float cornerY = 6f - py;
                    return cornerX * cornerX + cornerY * cornerY <= 25f;
                }

                if (py <= 22.5f)
                    return true;

                float dy = py - 22.5f;
                return dx * dx + dy * dy <= 15f * 15f;
            }

            // Pointed top and bottom, widest a little below the middle
            // (where the ribbon goes), like a kite
            case BadgeShape.Diamond:
            {
                float halfWidth = py <= 22f ? 15.5f * (py - 0.5f) / 21.5f : 37.5f - py;
                return dx <= halfWidth;
            }

            // A box with its corners cut off
            default:
            {
                float dy = Mathf.Abs(py - 19f);
                return dx <= 15f && dy <= 18f && dx + dy <= 26f;
            }
        }
    }

    // The shirt's pattern on the badge: stripes, hoops, halves, or the
    // sleeve colour down both sides
    static Color FieldColour(Kit kit, float px, float py)
    {
        float cx = Width / 2f;

        switch (kit.pattern)
        {
            case KitPattern.Stripes:
                return (Mathf.FloorToInt((px - cx) / 5f + 0.5f) & 1) == 1 ? kit.second : kit.shirt;

            case KitPattern.Hoops:
                return (Mathf.FloorToInt(py / 5f) & 1) == 1 ? kit.second : kit.shirt;

            case KitPattern.Halves:
                return px > cx ? kit.second : kit.shirt;
        }

        if (kit.sleeves.HasValue && Mathf.Abs(px - cx) > 9f)
            return kit.sleeves.Value;

        return kit.shirt;
    }

    // The badge's second colour (the ribbon): sleeves, then the pattern's
    // colour, then shorts or socks if they differ from the shirt, then
    // plain white or black
    static Color Accent(Kit kit)
    {
        if (kit.sleeves.HasValue)
            return kit.sleeves.Value;

        if (kit.pattern != KitPattern.Plain)
            return kit.second;

        if (Clubs.Distance(kit.shorts, kit.shirt) > 0.6f)
            return kit.shorts;

        if (Clubs.Distance(kit.socks, kit.shirt) > 0.6f)
            return kit.socks;

        return Luminance(kit.shirt) > 0.5f ? RetroStyle.Ink : White;
    }

    // Whichever choice stands out most from both colours
    static Color Contrasting(Color[] choices, Color a, Color b)
    {
        Color best = choices[0];
        float bestScore = -1f;

        foreach (Color choice in choices)
        {
            float score = Mathf.Min(Clubs.Distance(choice, a), Clubs.Distance(choice, b));

            if (score > bestScore)
            {
                bestScore = score;
                best = choice;
            }
        }

        return best;
    }

    // ---------------- Emblems ----------------

    static string[] EmblemArt(BadgeEmblem emblem)
    {
        switch (emblem)
        {
            case BadgeEmblem.Stars: return Stars;
            case BadgeEmblem.Ball: return Ball;
            case BadgeEmblem.Crown: return Crown;
            case BadgeEmblem.Tower: return Tower;
            case BadgeEmblem.Anchor: return Anchor;
            case BadgeEmblem.Bolt: return Bolt;
            case BadgeEmblem.Sun: return Sun;
            default: return Star;
        }
    }

    // Draws an emblem centred on (centreX, centreY), with a dark outline,
    // inside the shape only
    static void DrawEmblem(string[] art, int centreX, int centreY, Color colour,
        bool[] inside, Color[] pixels, int width, int height)
    {
        int rows = art.Length;
        int columns = art[0].Length;
        int left = centreX - columns / 2;
        int top = centreY - rows / 2;

        // Outline first: every spot next to the emblem
        for (int y = -1; y <= rows; y++)
        {
            for (int x = -1; x <= columns; x++)
            {
                if (Lit(art, x, y))
                    continue;

                bool near = false;

                for (int dy = -1; dy <= 1 && !near; dy++)
                {
                    for (int dx = -1; dx <= 1 && !near; dx++)
                        near = Lit(art, x + dx, y + dy);
                }

                int i = Index(left + x, top + y, width, height);

                if (near && i >= 0 && inside[i])
                    pixels[i] = RetroStyle.Ink;
            }
        }

        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < columns; x++)
            {
                char c = art[y][x];

                if (c == '.')
                    continue;

                int i = Index(left + x, top + y, width, height);

                if (i < 0 || !inside[i])
                    continue;

                pixels[i] =
                    c == 'W' ? White :
                    c == 'K' ? RetroStyle.Ink :
                    colour;
            }
        }
    }

    static bool Lit(string[] art, int x, int y)
    {
        return y >= 0 && y < art.Length && x >= 0 && x < art[y].Length && art[y][x] != '.';
    }

    // ---------------- Pixels ----------------

    // Badge pixel (x right, y down) to texture index (rows go up), allowing
    // for the one-pixel border. -1 if it's off the texture.
    static int Index(int x, int y, int width, int height)
    {
        int tx = x + 1;
        int ty = height - 2 - y;

        if (tx < 0 || tx >= width || ty < 0 || ty >= height)
            return -1;

        return ty * width + tx;
    }

    // Texture coordinates from here on
    static bool In(bool[] inside, int x, int y, int width, int height)
    {
        return x >= 0 && x < width && y >= 0 && y < height && inside[y * width + x];
    }

    static bool Touches(bool[] inside, int x, int y, int width, int height)
    {
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                if (In(inside, x + dx, y + dy, width, height))
                    return true;
            }
        }

        return false;
    }

    static float Luminance(Color colour)
    {
        return 0.2126f * colour.r + 0.7152f * colour.g + 0.0722f * colour.b;
    }
}
