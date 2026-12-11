using System.Collections.Generic;
using UnityEngine;

// The home club's ground, worked out as plain geometry and pictures: a
// stand along each touchline and behind each goal as its Ground says, the
// corners filled in or left open with floodlight pylons, a crowd in the
// club's colours with the visitors in one end, and advertising boards
// round the cloth. Chunky and toy-like, like the plastic stands of a table
// football set. StadiumBuilder turns it into meshes and materials; nothing
// here touches the scene, so it can be drawn outside the game too.
public class StadiumModel
{
    // What a surface is painted with: one material each
    public enum Paint
    {
        Structure,
        Crowd,
        AwayCrowd,
        Club,
        Roof,
        Fascia,
        Boards,
        Lamps
    }

    public const int PaintCount = 8;

    // ---------------- Sizes (world units; a player figure is about 1.2) ----------------

    // From the edge of the cloth to the front of the stands, and to the boards
    private const float StandGap = 0.9f;
    private const float BoardGap = 0.35f;
    private const float BoardHeight = 0.5f;
    private const float BoardThickness = 0.1f;

    // How far past the pitch the stands reach along each side
    private const float Overrun = 1.5f;

    // Seated rows, and the shallower steps of a standing terrace
    private const float RowDepth = 0.7f;
    private const float RowRise = 0.42f;
    private const float TerraceDepth = 0.55f;
    private const float TerraceRise = 0.3f;

    // The wall at the front of the bottom tier, and the balcony an upper
    // tier stands on
    private const float FrontWall = 0.55f;
    private const float TerraceWall = 0.4f;
    private const float Balcony = 1f;
    private const float TierGap = 1.9f;

    private const float RoofClearance = 1.9f;
    private const float TerraceRoofClearance = 1.6f;
    private const float RoofThickness = 0.25f;
    private const float FasciaDrop = 0.7f;
    private const float FasciaDepth = 0.12f;
    private const float BackWall = 0.3f;

    // One spectator's width; the crowd picture has 64 seats across
    private const float SeatWidth = 0.42f;
    private const int CrowdSeats = 64;
    private const int CrowdRows = 8;
    private const int CrowdCell = 8;

    private const float PylonHeight = 18f;

    // ---------------- What it makes ----------------

    // A picture, bottom row first (as Texture2D wants it)
    public class Picture
    {
        public readonly int width;
        public readonly int height;
        public readonly Color32[] pixels;

        public Picture(int width, int height, Color32 fill)
        {
            this.width = width;
            this.height = height;
            pixels = new Color32[width * height];

            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = fill;
        }

        public void Set(int x, int y, Color32 colour)
        {
            if (x >= 0 && x < width && y >= 0 && y < height)
                pixels[y * width + x] = colour;
        }
    }

    // One part of the ground. A stand is only ever seen from the pitch side:
    // once the camera is behind the line of its front (on the table, past
    // 'front' in the 'outward' direction) it's hidden, as on TV, where the
    // camera sits in the main stand. Boards and pylons never hide.
    public class Piece
    {
        public readonly string name;
        public readonly bool hideWhenInTheWay;
        public Vector3 front;
        public Vector3 outward;
        public readonly List<Vector3> vertices = new List<Vector3>();
        public readonly List<Vector3> normals = new List<Vector3>();
        public readonly List<Vector2> uvs = new List<Vector2>();
        public readonly List<int>[] triangles = new List<int>[PaintCount];

        public Piece(string name, bool hideWhenInTheWay)
        {
            this.name = name;
            this.hideWhenInTheWay = hideWhenInTheWay;

            for (int i = 0; i < PaintCount; i++)
                triangles[i] = new List<int>();
        }

        public Bounds Bounds
        {
            get
            {
                if (vertices.Count == 0)
                    return new Bounds();

                Bounds bounds = new Bounds(vertices[0], Vector3.zero);

                foreach (Vector3 vertex in vertices)
                    bounds.Encapsulate(vertex);

                return bounds;
            }
        }

        // A flat four-cornered face, corners in order round its edge,
        // facing whichever way 'facing' points
        public void Quad(Paint paint, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing,
            Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a);

            if (normal.sqrMagnitude < 1e-10f)
                normal = Vector3.Cross(c - a, d - a);

            if (normal.sqrMagnitude < 1e-10f)
                return;

            bool flip = Vector3.Dot(normal, facing) < 0f;
            normal = (flip ? -normal : normal).normalized;

            int start = vertices.Count;

            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            vertices.Add(d);

            uvs.Add(ua);
            uvs.Add(ub);
            uvs.Add(uc);
            uvs.Add(ud);

            for (int i = 0; i < 4; i++)
                normals.Add(normal);

            List<int> list = triangles[(int)paint];

            // Clockwise as seen from the front
            if (flip)
            {
                list.Add(start);
                list.Add(start + 2);
                list.Add(start + 1);
                list.Add(start);
                list.Add(start + 3);
                list.Add(start + 2);
            }
            else
            {
                list.Add(start);
                list.Add(start + 1);
                list.Add(start + 2);
                list.Add(start);
                list.Add(start + 2);
                list.Add(start + 3);
            }
        }

        public void Quad(Paint paint, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing)
        {
            Quad(paint, a, b, c, d, facing, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        }
    }

    public readonly List<Piece> pieces = new List<Piece>();

    public Picture crowd;
    public Picture awayCrowd;
    public Picture fascia;
    public Picture boards;
    public Picture lamps;

    public Color structureColour = new Color(0.7f, 0.7f, 0.68f, 1f);
    public Color roofColour = new Color(0.33f, 0.35f, 0.38f, 1f);
    public Color clubColour;

    // ---------------- Building it ----------------

    // Where a stand sits: its front centre on the table, the way out
    // from the pitch, and along it (left to right as seen from the pitch).
    // depthScale squeezes everything away from the front (corner stands).
    struct Frame
    {
        public Vector3 origin;
        public Vector3 along;
        public Vector3 outward;
        public float depthScale;

        public Frame(Vector3 origin, Vector3 outward, float depthScale = 1f)
        {
            this.origin = origin;
            this.outward = outward.normalized;
            along = Vector3.Cross(Vector3.up, this.outward).normalized;
            this.depthScale = depthScale;
        }

        public Vector3 Point(float x, float y, float z)
        {
            return origin + along * x + Vector3.up * y + outward * (z * depthScale);
        }
    }

    // One deck of rows: its front, how high its first row is, where its
    // underside is, and where it stands on the ground rather than on the
    // tier below (upper tiers hang over the back rows of the one below)
    class Tier
    {
        public float front;
        public float firstRow;
        public float underside;
        public float supportedFrom;
        public int rows;
        public float depth;
        public float rise;

        public float Back => front + rows * depth;
        public float Top => firstRow + (rows - 1) * rise;
    }

    class StandShape
    {
        public readonly List<Tier> tiers = new List<Tier>();
        public bool roof;
        public bool posts;
        public float roofFront;
        public float roofHeight;

        public float Back => tiers[tiers.Count - 1].Back;
        public float Top => tiers[tiers.Count - 1].Top;
    }

    static StandShape ShapeOf(StandType type)
    {
        StandShape shape = new StandShape();

        switch (type)
        {
            case StandType.Terrace:
            case StandType.CoveredTerrace:
            {
                int rows = type == StandType.Terrace ? 6 : 7;
                shape.tiers.Add(new Tier { front = 0f, firstRow = TerraceWall, underside = 0f, supportedFrom = 0f, rows = rows, depth = TerraceDepth, rise = TerraceRise });

                if (type == StandType.CoveredTerrace)
                {
                    shape.roof = true;
                    shape.posts = true;
                    shape.roofFront = 0f;
                    shape.roofHeight = shape.Top + TerraceRoofClearance;
                }

                return shape;
            }

            case StandType.SingleTier:
            case StandType.TwoTier:
            case StandType.BigSingleTier:
            case StandType.ThreeTier:
            {
                // Rows in each deck, and how many of the deck below each
                // upper deck hangs over
                int[] rows =
                    type == StandType.SingleTier ? new[] { 10 } :
                    type == StandType.BigSingleTier ? new[] { 20 } :
                    type == StandType.TwoTier ? new[] { 8, 9 } :
                    new[] { 8, 7, 10 };

                int[] overhang = { 0, 3, 2 };

                if (type == StandType.ThreeTier)
                    overhang = new[] { 0, 2, 3 };

                Tier below = null;

                for (int i = 0; i < rows.Length; i++)
                {
                    Tier tier = new Tier { rows = rows[i], depth = RowDepth, rise = RowRise };

                    if (below == null)
                    {
                        tier.front = 0f;
                        tier.firstRow = FrontWall;
                        tier.underside = 0f;
                        tier.supportedFrom = 0f;
                    }
                    else
                    {
                        tier.front = below.Back - overhang[i] * RowDepth;
                        tier.firstRow = below.Top + TierGap;
                        tier.underside = tier.firstRow - Balcony;
                        tier.supportedFrom = below.Back;
                    }

                    shape.tiers.Add(tier);
                    below = tier;
                }

                shape.roof = true;
                shape.roofFront = shape.tiers.Count == 1 ? 2f * RowDepth : shape.tiers[shape.tiers.Count - 1].front + RowDepth;
                shape.roofHeight = shape.Top + RoofClearance;

                return shape;
            }
        }

        return null;
    }

    // Bigger stands come later: a filled corner takes the smaller of the
    // two stands it joins
    static StandType Smaller(StandType a, StandType b)
    {
        return (int)a < (int)b ? a : b;
    }

    public static StadiumModel Make(
        Club home,
        Club away,
        float left,
        float right,
        float near,
        float far,
        float clothMargin)
    {
        StadiumModel model = new StadiumModel();
        Ground ground = home.ground ?? Ground.Plain;

        Kit homeKit = home.home;
        Kit awayKit = away != null ? away.home : homeKit;

        model.clubColour = homeKit.shirt;

        // Seats in the club's colour, darker
        Color seats = Color.Lerp(homeKit.shirt, Color.black, 0.35f);
        int seed = Seed(home.code);

        model.crowd = CrowdPicture(homeKit, seats, seed);
        model.awayCrowd = CrowdPicture(awayKit, seats, seed + 7);
        model.boards = BoardsPicture(home);
        model.lamps = LampsPicture();

        float midX = (left + right) * 0.5f;
        float midZ = (near + far) * 0.5f;
        float halfLength = (right - left) * 0.5f;
        float halfWidth = (far - near) * 0.5f;

        // Fronts of the stands, and how far along each side they reach
        float sideFront = halfWidth + clothMargin + StandGap;
        float endFront = halfLength + clothMargin + StandGap;
        float sideReach = halfLength + Overrun;
        float endReach = halfWidth + Overrun;

        Vector3 centre = new Vector3(midX, 0f, midZ);

        string fasciaText = ground.name ?? home.name;
        model.fascia = TextStrip(fasciaText, homeKit.shirt, 2f * sideReach / (FasciaDrop + RoofThickness));

        // The four sides
        model.AddStand("Main Stand", ground.main,
            new Frame(centre + new Vector3(0f, 0f, -sideFront), Vector3.back), sideReach, 0f, false, 0f, 0f);

        // The visitors go in the right end; failing that the left end,
        // failing that the right of the opposite stand. They take the
        // right-hand part of it, as seen from the pitch.
        bool awayOpposite = ground.right == StandType.None && ground.left == StandType.None;

        model.AddStand("Opposite Stand", ground.opposite,
            new Frame(centre + new Vector3(0f, 0f, sideFront), Vector3.forward), sideReach, 0f, true,
            awayOpposite ? sideReach * 0.4f : 0f, awayOpposite ? sideReach : 0f);

        bool awayLeft = ground.right == StandType.None && ground.left != StandType.None;
        bool awayRight = ground.right != StandType.None;

        model.AddStand("Left End", ground.left,
            new Frame(centre + new Vector3(-endFront, 0f, 0f), Vector3.left), endReach, 0f, false,
            awayLeft ? endReach * 0.2f : 0f, awayLeft ? endReach : 0f);

        model.AddStand("Right End", ground.right,
            new Frame(centre + new Vector3(endFront, 0f, 0f), Vector3.right), endReach, 0f, false,
            awayRight ? endReach * 0.2f : 0f, awayRight ? endReach : 0f);

        // The corners
        foreach (float sx in new[] { -1f, 1f })
        {
            foreach (float sz in new[] { -1f, 1f })
            {
                StandType side = sz < 0f ? ground.main : ground.opposite;
                StandType end = sx < 0f ? ground.left : ground.right;
                StandType corner = ground.filledCorners ? Smaller(side, end) : StandType.None;

                if (corner != StandType.None)
                {
                    // From the end of the side stand to the end of the end
                    // stand, at 45 degrees. Squeezed by 1/sqrt 2 and
                    // widening as it goes back, so its sides lie along the
                    // ends of those stands and its rows meet theirs.
                    Vector3 a = centre + new Vector3(sx * sideReach, 0f, sz * sideFront);
                    Vector3 b = centre + new Vector3(sx * endFront, 0f, sz * endReach);
                    Vector3 outward = new Vector3(sx, 0f, sz);

                    model.AddStand("Corner", corner,
                        new Frame((a + b) * 0.5f, outward, 1f / Mathf.Sqrt(2f)),
                        Vector3.Distance(a, b) * 0.5f, 1f, false, 0f, 0f);
                }
                else
                {
                    Vector3 foot = centre + new Vector3(sx * (endFront + 1.4f), 0f, sz * (sideFront + 1.4f));
                    model.AddPylon(foot, centre);
                }
            }
        }

        model.AddBoards(centre, halfLength, halfWidth, clothMargin);

        return model;
    }

    // ---------------- Stands ----------------

    // A stand of the given kind, halfReach either side of the frame's
    // centre. flare widens it going back (1 for corners: with their frame's
    // squeeze, that's 45 degrees each side). The visitors sit between
    // awayFrom and awayTo along it.
    void AddStand(string name, StandType type, Frame frame, float halfReach, float flare,
        bool named, float awayFrom, float awayTo)
    {
        StandShape shape = ShapeOf(type);

        if (shape == null)
            return;

        // Flare is per unit of real depth; the frame squeezes depth
        float spread = flare * frame.depthScale;
        bool corner = flare > 0f;

        Piece piece = new Piece(name, true)
        {
            front = frame.origin,
            outward = frame.outward
        };

        pieces.Add(piece);

        for (int t = 0; t < shape.tiers.Count; t++)
        {
            Tier tier = shape.tiers[t];

            AddTier(piece, frame, tier, t, halfReach, spread, true, awayFrom, awayTo,
                t > 0 ? shape.tiers[t - 1] : null);
        }

        float back = shape.Back;
        float wallTop = shape.roof ? shape.roofHeight : shape.Top + 0.7f;

        // The back wall
        Block(piece, frame, halfReach, spread, 0f, wallTop, back, back + BackWall,
            Paint.Structure, Paint.Structure, true);

        if (!shape.roof)
            return;

        // The roof, and the fascia board along its front
        float roofFront = shape.roofFront;

        Block(piece, frame, halfReach, spread, shape.roofHeight, shape.roofHeight + RoofThickness,
            roofFront, back + BackWall, Paint.Roof, Paint.Roof, true, Paint.Structure);

        FasciaBoard(piece, frame, halfReach, spread, shape.roofHeight - FasciaDrop,
            shape.roofHeight + RoofThickness, roofFront - FasciaDepth, roofFront,
            named ? Paint.Fascia : Paint.Club, true);

        // A covered terrace's roof stands on posts along the front
        if (shape.posts && !corner)
        {
            int count = Mathf.Max(2, Mathf.RoundToInt(halfReach * 2f / 6f) + 1);

            for (int i = 0; i < count; i++)
            {
                float x = Mathf.Lerp(-halfReach + 0.4f, halfReach - 0.4f, i / (float)(count - 1));

                Box(piece, frame, x - 0.09f, x + 0.09f, 0f, shape.roofHeight, 0.06f, 0.24f, Paint.Structure);
            }
        }
    }

    // A deck's rows (the crowd on every step), its front wall in the club's
    // colour, and its sides, underside and back
    void AddTier(Piece piece, Frame frame, Tier tier, int tierIndex, float halfReach, float spread,
        bool ends, float awayFrom, float awayTo, Tier below)
    {
        float seatTile = SeatWidth * CrowdSeats;

        for (int r = 0; r < tier.rows; r++)
        {
            float z0 = tier.front + r * tier.depth;
            float z1 = z0 + tier.depth;
            float y = tier.firstRow + r * tier.rise;
            float lower = r == 0 ? tier.underside : y - tier.rise;

            int pictureRow = (tierIndex * 3 + r) % CrowdRows;
            float v0 = pictureRow / (float)CrowdRows;
            float v1 = (pictureRow + 1) / (float)CrowdRows;

            // The front of this step: the deck's front wall for the first
            // row, otherwise the backs of the row in front
            float frontHalf = halfReach + spread * z0;

            if (r == 0)
            {
                piece.Quad(Paint.Club,
                    frame.Point(-frontHalf, lower, z0), frame.Point(frontHalf, lower, z0),
                    frame.Point(frontHalf, y, z0), frame.Point(-frontHalf, y, z0),
                    -frame.outward);
            }
            else
            {
                CrowdStrip(piece, frame, -frontHalf, frontHalf, -frontHalf, frontHalf,
                    lower, z0, y, z0, v0, v1, seatTile, awayFrom, awayTo, -frame.outward);
            }

            // The step itself, with its row of spectators
            float backHalf = halfReach + spread * z1;

            CrowdStrip(piece, frame, -frontHalf, frontHalf, -backHalf, backHalf,
                y, z0, y, z1, v0, v1, seatTile, awayFrom, awayTo, Vector3.up);

            // The sides: a column under each step (slanting out with the
            // stand where it widens)
            if (ends)
            {
                float floor = z0 >= tier.supportedFrom - 0.001f && below != null ? 0f : tier.underside;

                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 c0 = frame.Point(side * frontHalf, floor, z0);
                    Vector3 c1 = frame.Point(side * backHalf, floor, z1);
                    Vector3 c2 = frame.Point(side * backHalf, y, z1);
                    Vector3 c3 = frame.Point(side * frontHalf, y, z0);

                    // Facing away from the middle of the stand
                    piece.Quad(Paint.Structure, c0, c1, c2, c3, Vector3.Cross(Vector3.up, c1 - c0) * side);
                }
            }
        }

        if (below == null)
            return;

        // An upper deck's underside where it hangs over the deck below,
        // and the wall behind that deck up to it
        float overhangEnd = Mathf.Min(tier.supportedFrom, tier.Back);
        float h0 = halfReach + spread * tier.front;
        float h1 = halfReach + spread * overhangEnd;

        piece.Quad(Paint.Structure,
            frame.Point(-h0, tier.underside, tier.front), frame.Point(h0, tier.underside, tier.front),
            frame.Point(h1, tier.underside, overhangEnd), frame.Point(-h1, tier.underside, overhangEnd),
            Vector3.down);

        float hb = halfReach + spread * tier.supportedFrom;

        piece.Quad(Paint.Structure,
            frame.Point(-hb, below.Top, tier.supportedFrom), frame.Point(hb, below.Top, tier.supportedFrom),
            frame.Point(hb, tier.underside, tier.supportedFrom), frame.Point(-hb, tier.underside, tier.supportedFrom),
            -frame.outward);
    }

    // A strip of crowd from (y0, z0) to (y1, z1) across the stand: a step
    // or the back of one. Where it passes the away section it's painted
    // with the away crowd.
    void CrowdStrip(Piece piece, Frame frame, float a0, float a1, float b0, float b1,
        float y0, float z0, float y1, float z1, float v0, float v1, float seatTile,
        float awayFrom, float awayTo, Vector3 facing)
    {
        // Cut points along the stand, as shares of the way across
        List<float> cuts = new List<float> { 0f, 1f };

        if (awayTo > awayFrom)
        {
            foreach (float x in new[] { awayFrom, awayTo })
            {
                float share = Mathf.InverseLerp(a0, a1, x);

                if (share > 0.001f && share < 0.999f)
                    cuts.Add(share);
            }

            cuts.Sort();
        }

        for (int i = 0; i < cuts.Count - 1; i++)
        {
            float s0 = cuts[i];
            float s1 = cuts[i + 1];

            float fa = Mathf.Lerp(a0, a1, s0);
            float fb = Mathf.Lerp(a0, a1, s1);
            float ba = Mathf.Lerp(b0, b1, s0);
            float bb = Mathf.Lerp(b0, b1, s1);

            float middle = (fa + fb) * 0.5f;
            bool away = awayTo > awayFrom && middle > awayFrom && middle < awayTo;

            piece.Quad(away ? Paint.AwayCrowd : Paint.Crowd,
                frame.Point(fa, y0, z0), frame.Point(fb, y0, z0),
                frame.Point(bb, y1, z1), frame.Point(ba, y1, z1),
                facing,
                new Vector2(fa / seatTile, v0), new Vector2(fb / seatTile, v0),
                new Vector2(bb / seatTile, v1), new Vector2(ba / seatTile, v1));
        }
    }

    // A block the width of the stand (widening by 'spread' going back),
    // from y0 to y1 and z0 to z1: its front, back, top, and if asked its
    // ends and underside
    static void Block(Piece piece, Frame frame, float halfReach, float spread, float y0, float y1, float z0, float z1,
        Paint front, Paint rest, bool ends, Paint? bottom = null)
    {
        float h0 = halfReach + spread * z0;
        float h1 = halfReach + spread * z1;

        Vector3 f0 = frame.Point(-h0, y0, z0), f1 = frame.Point(h0, y0, z0);
        Vector3 f2 = frame.Point(h0, y1, z0), f3 = frame.Point(-h0, y1, z0);
        Vector3 b0 = frame.Point(-h1, y0, z1), b1 = frame.Point(h1, y0, z1);
        Vector3 b2 = frame.Point(h1, y1, z1), b3 = frame.Point(-h1, y1, z1);

        piece.Quad(front, f0, f1, f2, f3, -frame.outward);
        piece.Quad(rest, b0, b1, b2, b3, frame.outward);
        piece.Quad(rest, f3, f2, b2, b3, Vector3.up);

        if (bottom.HasValue)
            piece.Quad(bottom.Value, f0, f1, b1, b0, Vector3.down);

        if (ends)
        {
            piece.Quad(rest, f0, b0, b3, f3, -frame.along);
            piece.Quad(rest, f1, b1, b2, f2, frame.along);
        }
    }

    // The board along the front of a roof; the named one carries the
    // club's (or ground's) name across its whole length
    void FasciaBoard(Piece piece, Frame frame, float halfReach, float spread, float y0, float y1,
        float z0, float z1, Paint front, bool ends)
    {
        float h0 = halfReach + spread * z0;
        float h1 = halfReach + spread * z1;

        Vector3 f0 = frame.Point(-h0, y0, z0), f1 = frame.Point(h0, y0, z0);
        Vector3 f2 = frame.Point(h0, y1, z0), f3 = frame.Point(-h0, y1, z0);
        Vector3 b0 = frame.Point(-h1, y0, z1), b1 = frame.Point(h1, y0, z1);
        Vector3 b2 = frame.Point(h1, y1, z1), b3 = frame.Point(-h1, y1, z1);

        piece.Quad(front, f0, f1, f2, f3, -frame.outward,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f));

        piece.Quad(Paint.Club, f0, f1, b1, b0, Vector3.down);
        piece.Quad(Paint.Club, f3, f2, b2, b3, Vector3.up);

        if (ends)
        {
            piece.Quad(Paint.Club, f0, b0, b3, f3, -frame.along);
            piece.Quad(Paint.Club, f1, b1, b2, f2, frame.along);
        }
    }

    // A plain box in a stand's frame (posts)
    static void Box(Piece piece, Frame frame, float x0, float x1, float y0, float y1, float z0, float z1, Paint paint)
    {
        Vector3 p000 = frame.Point(x0, y0, z0), p100 = frame.Point(x1, y0, z0);
        Vector3 p010 = frame.Point(x0, y1, z0), p110 = frame.Point(x1, y1, z0);
        Vector3 p001 = frame.Point(x0, y0, z1), p101 = frame.Point(x1, y0, z1);
        Vector3 p011 = frame.Point(x0, y1, z1), p111 = frame.Point(x1, y1, z1);

        piece.Quad(paint, p000, p100, p110, p010, -frame.outward);
        piece.Quad(paint, p001, p101, p111, p011, frame.outward);
        piece.Quad(paint, p000, p001, p011, p010, -frame.along);
        piece.Quad(paint, p100, p101, p111, p110, frame.along);
        piece.Quad(paint, p010, p110, p111, p011, Vector3.up);
    }

    // ---------------- Floodlights and boards ----------------

    // A floodlight pylon in an open corner, its lamps turned to the pitch
    void AddPylon(Vector3 foot, Vector3 pitchCentre)
    {
        Piece piece = new Piece("Floodlight", false);
        pieces.Add(piece);

        const float baseHalf = 0.35f;
        const float topHalf = 0.18f;

        Vector3[] corners = { new Vector3(-1f, 0f, -1f), new Vector3(1f, 0f, -1f), new Vector3(1f, 0f, 1f), new Vector3(-1f, 0f, 1f) };

        for (int i = 0; i < 4; i++)
        {
            Vector3 c0 = corners[i];
            Vector3 c1 = corners[(i + 1) % 4];
            Vector3 facing = (c0 + c1).normalized;

            piece.Quad(Paint.Structure,
                foot + c0 * baseHalf, foot + c1 * baseHalf,
                foot + c1 * topHalf + Vector3.up * PylonHeight, foot + c0 * topHalf + Vector3.up * PylonHeight,
                facing);
        }

        // The lamp head, tipped towards the middle of the pitch
        Vector3 head = foot + Vector3.up * (PylonHeight + 0.6f);
        Vector3 target = pitchCentre + Vector3.up * 2f;
        Vector3 back = (head - target).normalized;
        Vector3 across = Vector3.Cross(Vector3.up, back).normalized;
        Vector3 up = Vector3.Cross(back, across).normalized;

        const float halfWide = 1.6f;
        const float halfHigh = 0.9f;
        const float deep = 0.3f;

        Vector3 Corner(float x, float y, float z) => head + across * x + up * y + back * z;

        Vector3 f0 = Corner(-halfWide, -halfHigh, 0f), f1 = Corner(halfWide, -halfHigh, 0f);
        Vector3 f2 = Corner(halfWide, halfHigh, 0f), f3 = Corner(-halfWide, halfHigh, 0f);
        Vector3 b0 = Corner(-halfWide, -halfHigh, deep), b1 = Corner(halfWide, -halfHigh, deep);
        Vector3 b2 = Corner(halfWide, halfHigh, deep), b3 = Corner(-halfWide, halfHigh, deep);

        piece.Quad(Paint.Lamps, f0, f1, f2, f3, -back,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f));

        piece.Quad(Paint.Structure, b0, b1, b2, b3, back);
        piece.Quad(Paint.Structure, f3, f2, b2, b3, up);
        piece.Quad(Paint.Structure, f0, f1, b1, b0, -up);
        piece.Quad(Paint.Structure, f0, b0, b3, f3, -across);
        piece.Quad(Paint.Structure, f1, b1, b2, f2, across);
    }

    // Advertising boards just off the cloth, along both touchlines and
    // behind both goals
    void AddBoards(Vector3 centre, float halfLength, float halfWidth, float clothMargin)
    {
        Piece piece = new Piece("Boards", false);
        pieces.Add(piece);

        // Along the touchlines, and behind the goals
        AddBoardRun(piece, new Frame(centre + new Vector3(0f, 0f, -(halfWidth + clothMargin + BoardGap)), Vector3.back), halfLength + 1f);
        AddBoardRun(piece, new Frame(centre + new Vector3(0f, 0f, halfWidth + clothMargin + BoardGap), Vector3.forward), halfLength + 1f);
        AddBoardRun(piece, new Frame(centre + new Vector3(-(halfLength + clothMargin + BoardGap), 0f, 0f), Vector3.left), halfWidth - 2f);
        AddBoardRun(piece, new Frame(centre + new Vector3(halfLength + clothMargin + BoardGap, 0f, 0f), Vector3.right), halfWidth - 2f);
    }

    static void AddBoardRun(Piece piece, Frame frame, float halfReach)
    {
        // Each picture repeat (two boards) is two units long
        const float repeat = 2f;

        Vector3 f0 = frame.Point(-halfReach, 0f, 0f), f1 = frame.Point(halfReach, 0f, 0f);
        Vector3 f2 = frame.Point(halfReach, BoardHeight, 0f), f3 = frame.Point(-halfReach, BoardHeight, 0f);
        Vector3 b0 = frame.Point(-halfReach, 0f, BoardThickness), b1 = frame.Point(halfReach, 0f, BoardThickness);
        Vector3 b2 = frame.Point(halfReach, BoardHeight, BoardThickness), b3 = frame.Point(-halfReach, BoardHeight, BoardThickness);

        piece.Quad(Paint.Boards, f0, f1, f2, f3, -frame.outward,
            new Vector2(-halfReach / repeat, 0f), new Vector2(halfReach / repeat, 0f),
            new Vector2(halfReach / repeat, 1f), new Vector2(-halfReach / repeat, 1f));

        piece.Quad(Paint.Structure, b0, b1, b2, b3, frame.outward);
        piece.Quad(Paint.Structure, f3, f2, b2, b3, Vector3.up);
        piece.Quad(Paint.Structure, f0, b0, b3, f3, -frame.along);
        piece.Quad(Paint.Structure, f1, b1, b2, f2, frame.along);
    }

    // ---------------- Pictures ----------------

    static int Seed(string text)
    {
        int seed = 17;

        foreach (char c in text)
            seed = seed * 31 + c;

        return seed & 0x7fffffff;
    }

    // Rows of spectators, mostly in the club's colours, on seats in the
    // club's colour; a few seats are empty
    static Picture CrowdPicture(Kit kit, Color seats, int seed)
    {
        Picture picture = new Picture(CrowdSeats * CrowdCell, CrowdRows * CrowdCell, seats);
        System.Random random = new System.Random(seed);

        // Shirts, scarves and coats, with how often each turns up
        List<Color> wear = new List<Color>();

        void Add(Color colour, int times)
        {
            for (int i = 0; i < times; i++)
                wear.Add(colour);
        }

        Add(kit.shirt, 7);

        if (kit.sleeves.HasValue)
            Add(kit.sleeves.Value, 2);

        if (kit.pattern != KitPattern.Plain)
            Add(kit.second, 3);

        Add(kit.shorts, 1);
        Add(new Color(0.93f, 0.93f, 0.93f), 1);
        Add(new Color(0.1f, 0.12f, 0.22f), 1);
        Add(new Color(0.12f, 0.12f, 0.13f), 1);
        Add(new Color(0.45f, 0.45f, 0.47f), 1);

        Color[] skins =
        {
            new Color(0.93f, 0.78f, 0.66f),
            new Color(0.84f, 0.64f, 0.48f),
            new Color(0.62f, 0.43f, 0.3f),
            new Color(0.4f, 0.26f, 0.18f)
        };

        Color seatBack = Color.Lerp(seats, Color.black, 0.3f);

        for (int row = 0; row < CrowdRows; row++)
        {
            for (int seat = 0; seat < CrowdSeats; seat++)
            {
                int x0 = seat * CrowdCell;
                int y0 = row * CrowdCell;

                // An empty seat: just its back
                if (random.NextDouble() < 0.08)
                {
                    for (int x = 1; x <= 6; x++)
                        picture.Set(x0 + x, y0 + 3, seatBack);

                    continue;
                }

                Color shirt = wear[random.Next(wear.Count)];
                float shade = 0.9f + (float)random.NextDouble() * 0.2f;
                shirt = new Color(Mathf.Clamp01(shirt.r * shade), Mathf.Clamp01(shirt.g * shade), Mathf.Clamp01(shirt.b * shade), 1f);

                Color skin = skins[random.Next(skins.Length)];
                Color hair = Color.Lerp(skin, Color.black, 0.65f);
                int lean = random.Next(-1, 2) * (random.NextDouble() < 0.3 ? 1 : 0);

                // Shoulders and body
                for (int y = 1; y <= 4; y++)
                {
                    for (int x = 1; x <= 6; x++)
                    {
                        Color c = x == 1 || x == 6 ? Color.Lerp(shirt, Color.black, 0.2f) : shirt;
                        picture.Set(x0 + x, y0 + y, c);
                    }
                }

                // Head, and hair on top
                for (int y = 5; y <= 6; y++)
                {
                    for (int x = 2; x <= 5; x++)
                        picture.Set(x0 + x + lean, y0 + y, y == 6 && random.NextDouble() < 0.5 ? hair : skin);
                }

                // Now and then a scarf held up, or an arm in the air
                if (random.NextDouble() < 0.12)
                {
                    for (int x = 0; x <= 7; x++)
                        picture.Set(x0 + x, y0 + 4, kit.pattern != KitPattern.Plain && x % 2 == 0 ? kit.second : kit.shirt);
                }
                else if (random.NextDouble() < 0.08)
                {
                    picture.Set(x0 + 6, y0 + 5, shirt);
                    picture.Set(x0 + 7, y0 + 6, skin);
                }
            }
        }

        return picture;
    }

    // A name in big pixel letters, centred on a strip of the given colour
    // as long as the board it goes on (aspect: length over height)
    static Picture TextStrip(string text, Color background, float aspect)
    {
        const int height = 16;
        int width = Mathf.Clamp(Mathf.RoundToInt(height * aspect), 32, 2048);

        Picture picture = new Picture(width, height, background);
        Color ink = Luminance(background) > 0.55f ? new Color(0.05f, 0.06f, 0.16f) : new Color(0.97f, 0.97f, 0.97f);
        Color edge = Color.Lerp(background, Color.black, 0.35f);

        for (int x = 0; x < width; x++)
        {
            picture.Set(x, 0, edge);
            picture.Set(x, height - 1, edge);
        }

        DrawText(picture, text, width / 2, height / 2, 2, ink);

        return picture;
    }

    // Two boards side by side: the club's code on its colour, and on white
    static Picture BoardsPicture(Club club)
    {
        const int panel = 64;
        const int height = 32;

        Color shirt = club.home.shirt;
        Color white = new Color(0.96f, 0.96f, 0.96f);
        Color dark = new Color(0.08f, 0.08f, 0.1f);

        Picture picture = new Picture(panel * 2, height, shirt);

        for (int x = panel; x < panel * 2; x++)
        {
            for (int y = 0; y < height; y++)
                picture.Set(x, y, white);
        }

        Color onShirt = Luminance(shirt) > 0.55f ? new Color(0.05f, 0.06f, 0.16f) : white;
        Color onWhite = Luminance(shirt) > 0.7f ? new Color(0.05f, 0.06f, 0.16f) : shirt;

        DrawText(picture, club.code, panel / 2, height / 2, 2, onShirt);
        DrawText(picture, club.code, panel + panel / 2, height / 2, 2, onWhite);

        // A dark frame top and bottom, and between the boards
        for (int x = 0; x < panel * 2; x++)
        {
            for (int y = 0; y < 2; y++)
            {
                picture.Set(x, y, dark);
                picture.Set(x, height - 1 - y, dark);
            }
        }

        for (int y = 0; y < height; y++)
        {
            picture.Set(0, y, dark);
            picture.Set(panel, y, dark);
        }

        return picture;
    }

    // A floodlight's face: rows of bright lamps
    static Picture LampsPicture()
    {
        const int width = 64;
        const int height = 32;

        Picture picture = new Picture(width, height, new Color(0.16f, 0.16f, 0.18f));
        Color lamp = new Color(1f, 0.98f, 0.86f);
        Color rim = new Color(0.82f, 0.78f, 0.6f);

        for (int lx = 0; lx < 4; lx++)
        {
            for (int ly = 0; ly < 2; ly++)
            {
                float cx = 8f + lx * 16f;
                float cy = 8f + ly * 16f;

                for (int x = 0; x < width; x++)
                {
                    for (int y = 0; y < height; y++)
                    {
                        float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));

                        if (d < 5f)
                            picture.Set(x, y, d < 4f ? lamp : rim);
                    }
                }
            }
        }

        return picture;
    }

    // Text in the game's pixel font, 'scale' picture pixels per font pixel,
    // centred on (cx, cy); shrinks to fit if it's too long
    static void DrawText(Picture picture, string text, int cx, int cy, int scale, Color ink)
    {
        while (scale > 1 && (text.Length * PixelFont.CellWidth - 1) * scale > picture.width - 4)
            scale--;

        int textWidth = (text.Length * PixelFont.CellWidth - 1) * scale;
        int textHeight = PixelFont.GlyphHeight * scale;
        int left = cx - textWidth / 2;
        int top = cy + textHeight / 2 - 1;

        for (int i = 0; i < text.Length; i++)
        {
            for (int gy = 0; gy < PixelFont.GlyphHeight; gy++)
            {
                for (int gx = 0; gx < PixelFont.GlyphWidth; gx++)
                {
                    if (!PixelFont.IsLit(text[i], gx, gy))
                        continue;

                    for (int sy = 0; sy < scale; sy++)
                    {
                        for (int sx = 0; sx < scale; sx++)
                        {
                            picture.Set(
                                left + (i * PixelFont.CellWidth + gx) * scale + sx,
                                top - (gy * scale + sy),
                                ink);
                        }
                    }
                }
            }
        }
    }

    static float Luminance(Color colour)
    {
        return 0.2126f * colour.r + 0.7152f * colour.g + 0.0722f * colour.b;
    }
}
