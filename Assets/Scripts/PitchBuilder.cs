using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Dresses the pitch like a classic table football cloth: green felt with
// thin, crisp white markings (shooting lines too), laid on a wooden table
// in a dark room, with white goals and nets. Built in code (MatchManager
// adds this), so nothing in the scene changes. It only changes how things
// look: the surface the ball rolls on, the lines the game uses and the posts
// the ball bounces off are all exactly where they were.
public class PitchBuilder : MonoBehaviour
{
    [Header("Cloth")]
    public Color feltColour = new Color(0.16f, 0.47f, 0.2f, 1f);

    [Tooltip("How far the felt reaches past the lines")]
    public float clothMargin = 3.2f;

    [Header("Markings")]
    public Color lineColour = new Color(0.95f, 0.95f, 0.92f, 1f);

    [Tooltip("How wide the white lines are")]
    public float lineWidth = 0.07f;

    [Tooltip("The line across each half that marks the shooting area")]
    public bool shootingLines = true;

    [Header("Table")]
    public Color woodColour = new Color(0.55f, 0.34f, 0.19f, 1f);
    public Color roomColour = new Color(0.035f, 0.03f, 0.028f, 1f);

    [Header("Goals")]
    [Tooltip("How far back the nets go")]
    public float netDepth = 1.6f;

    public Color frameColour = new Color(0.95f, 0.95f, 0.95f, 1f);
    public Color netColour = new Color(0.92f, 0.92f, 0.92f, 0.9f);

    // Sizes of the markings, as shares of the pitch length (goal line to
    // goal line). The goals are big, as on a table football pitch, so the
    // boxes are a little bigger than on a real one.
    private const float PenaltyAreaDepth = 0.164f;
    private const float PenaltyAreaHalfWidth = 0.221f;
    private const float GoalAreaDepth = 0.065f;
    private const float GoalAreaHalfWidth = 0.12f;
    private const float PenaltySpotDistance = 0.106f;
    private const float CircleRadius = 0.102f;
    private const float CornerRadius = 0.022f;
    private const float SpotRadius = 0.0024f;
    private const float ShootingLineDistance = 0.25f;

    // The felt pattern repeats this often (world units)
    private const float FeltTile = 4f;
    private const float WoodTile = 12f;

    // Gap between the net strings
    private const float NetGap = 0.22f;

    // Textures, materials and meshes made here, to tidy up afterwards
    private readonly List<Object> made = new List<Object>();

    private Transform dressing;
    private Material template;
    private bool built;
    private bool rebuild;

    void Start()
    {
        if (BallBoundaries.Instance == null)
            return;

        // Before anything new is made, so only the old pitch is found
        HideOldPitch();
        Build();
    }

    // Changing a setting in the Inspector while playing rebuilds it all,
    // so the look can be tried out live
    void OnValidate()
    {
        if (built)
            rebuild = true;
    }

    void Update()
    {
        if (!rebuild)
            return;

        rebuild = false;

        if (dressing != null)
            Destroy(dressing.gameObject);

        DestroyMade();
        Build();
    }

    void OnDestroy()
    {
        DestroyMade();
    }

    void Build()
    {
        BallBoundaries lines = BallBoundaries.Instance;

        if (lines == null)
            return;

        // The lines the game itself uses
        float left = Mathf.Min(lines.blueGoalLineX, lines.redGoalLineX);
        float right = Mathf.Max(lines.blueGoalLineX, lines.redGoalLineX);
        float near = Mathf.Min(lines.topTouchlineZ, lines.bottomTouchlineZ);
        float far = Mathf.Max(lines.topTouchlineZ, lines.bottomTouchlineZ);

        template = FindPlateMaterial();
        dressing = new GameObject("Pitch Dressing").transform;

        BuildCloth(left, right, near, far);
        BuildMarkings(left, right, near, far);
        BuildTable(left, right, near, far);
        BuildGoals();
        DarkenRoom();

        built = true;
    }

    void DestroyMade()
    {
        foreach (Object thing in made)
        {
            if (thing != null)
                Destroy(thing);
        }

        made.Clear();
    }

    // ---------------- The cloth ----------------

    // The scene's own pitch keeps its collider - the ball and players still
    // move on it - but is no longer drawn
    void HideOldPitch()
    {
        foreach (MeshRenderer renderer in FindObjectsByType<MeshRenderer>())
        {
            Bounds bounds = renderer.bounds;

            bool bigFlatSheet =
                bounds.size.y < 0.05f &&
                bounds.size.x > 30f &&
                bounds.size.z > 20f &&
                Mathf.Abs(bounds.center.y) < 0.1f;

            if (bigFlatSheet)
                renderer.enabled = false;
        }
    }

    void BuildCloth(float left, float right, float near, float far)
    {
        float x0 = left - clothMargin;
        float x1 = right + clothMargin;
        float z0 = near - clothMargin;
        float z1 = far + clothMargin;

        Texture2D felt = Remember(FeltTexture());

        MeshBuilder cloth = new MeshBuilder();
        cloth.Flat(x0, x1, z0, z1, 0f, FeltTile);

        AddObject("Cloth", cloth.ToMesh("Cloth", made),
            LitMaterial("Felt", feltColour, felt, 0.05f), false);

        // A slightly darker hem round the edge
        const float hem = 0.25f;

        MeshBuilder edge = new MeshBuilder();
        edge.Flat(x0, x1, z0, z0 + hem, 0.002f, FeltTile);
        edge.Flat(x0, x1, z1 - hem, z1, 0.002f, FeltTile);
        edge.Flat(x0, x0 + hem, z0 + hem, z1 - hem, 0.002f, FeltTile);
        edge.Flat(x1 - hem, x1, z0 + hem, z1 - hem, 0.002f, FeltTile);

        Color hemColour = Color.Lerp(feltColour, Color.black, 0.25f);
        hemColour.a = 1f;

        AddObject("Cloth Hem", edge.ToMesh("Cloth Hem", made),
            LitMaterial("Felt Hem", hemColour, felt, 0.05f), false);
    }

    // ---------------- The markings ----------------

    void BuildMarkings(float left, float right, float near, float far)
    {
        float length = right - left;
        float midX = (left + right) * 0.5f;
        float midZ = (near + far) * 0.5f;

        // The soft-edged strip is about twice as wide as the line looks
        LineBuilder lines = new LineBuilder(0.004f, lineWidth / 0.52f * 0.5f, lineWidth * 0.5f, lineColour);

        // Touchlines, goal lines and the halfway line
        lines.Segment(left, near, right, near);
        lines.Segment(left, far, right, far);
        lines.Segment(left, near, left, far);
        lines.Segment(right, near, right, far);
        lines.Segment(midX, near, midX, far);

        // Centre circle and spot
        float radius = CircleRadius * length;

        lines.Arc(midX, midZ, radius, 0f, 360f);
        lines.Spot(midX, midZ, SpotRadius * length);

        foreach (float side in new[] { -1f, 1f })
        {
            float goalLine = side < 0f ? left : right;

            // Towards the middle of the pitch
            float inward = -side;

            // Penalty area
            float boxX = goalLine + inward * PenaltyAreaDepth * length;
            float boxZ = PenaltyAreaHalfWidth * length;

            lines.Segment(goalLine, midZ - boxZ, boxX, midZ - boxZ);
            lines.Segment(goalLine, midZ + boxZ, boxX, midZ + boxZ);
            lines.Segment(boxX, midZ - boxZ, boxX, midZ + boxZ);

            // Goal area
            float areaX = goalLine + inward * GoalAreaDepth * length;
            float areaZ = GoalAreaHalfWidth * length;

            lines.Segment(goalLine, midZ - areaZ, areaX, midZ - areaZ);
            lines.Segment(goalLine, midZ + areaZ, areaX, midZ + areaZ);
            lines.Segment(areaX, midZ - areaZ, areaX, midZ + areaZ);

            // Penalty spot, and the arc outside the penalty area
            float spotX = goalLine + inward * PenaltySpotDistance * length;

            lines.Spot(spotX, midZ, SpotRadius * length);

            float beyondSpot = (PenaltyAreaDepth - PenaltySpotDistance) * length;

            if (beyondSpot < radius)
            {
                float reach = Mathf.Acos(beyondSpot / radius) * Mathf.Rad2Deg;
                float facing = inward > 0f ? 0f : 180f;

                lines.Arc(spotX, midZ, radius, facing - reach, facing + reach);
            }

            // Shooting line, right across the pitch
            if (shootingLines)
            {
                float shootX = goalLine + inward * ShootingLineDistance * length;

                lines.Segment(shootX, near, shootX, far);
            }

            // Corner arcs
            foreach (float cornerZ in new[] { near, far })
            {
                float into = cornerZ == near ? 1f : -1f;

                float alongGoalLine = into > 0f ? 90f : 270f;
                float alongTouchline = inward > 0f ? 0f : 180f;

                lines.Arc(
                    goalLine,
                    cornerZ,
                    CornerRadius * length,
                    alongTouchline,
                    alongTouchline + Mathf.DeltaAngle(alongTouchline, alongGoalLine));
            }
        }

        // Drawn just after the solid things, before other see-through ones
        AddObject("Pitch Markings", lines.ToMesh("Pitch Markings", made),
            SoftMaterial("Pitch Markings", Remember(SoftLineTexture()), 2950), false);
    }

    // ---------------- Table and room ----------------

    // A wooden tabletop round the cloth (not under it, so the two can
    // never flicker against each other)
    void BuildTable(float left, float right, float near, float far)
    {
        const float reach = 70f;
        const float tuck = 0.1f;

        float x0 = left - clothMargin + tuck;
        float x1 = right + clothMargin - tuck;
        float z0 = near - clothMargin + tuck;
        float z1 = far + clothMargin - tuck;

        float outerX0 = left - reach;
        float outerX1 = right + reach;
        float outerZ0 = near - reach;
        float outerZ1 = far + reach;

        MeshBuilder table = new MeshBuilder();
        table.Flat(outerX0, outerX1, outerZ0, z0, -0.01f, WoodTile);
        table.Flat(outerX0, outerX1, z1, outerZ1, -0.01f, WoodTile);
        table.Flat(outerX0, x0, z0, z1, -0.01f, WoodTile);
        table.Flat(x1, outerX1, z0, z1, -0.01f, WoodTile);

        AddObject("Table", table.ToMesh("Table", made),
            LitMaterial("Table", woodColour, Remember(WoodTexture()), 0.35f), false);
    }

    // No sky - the table stands in a dark room
    void DarkenRoom()
    {
        CameraController controller = FindAnyObjectByType<CameraController>();

        Camera view =
            controller != null
            ? controller.GetComponent<Camera>()
            : FindAnyObjectByType<Camera>();

        if (view == null)
            return;

        view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = roomColour;
    }

    // ---------------- Goals ----------------

    void BuildGoals()
    {
        Material frame = LitMaterial("Goal Frame", frameColour, null, 0.6f);
        Material net = SoftMaterial("Goal Net", Remember(NetTexture()), 3000);

        HashSet<Transform> done = new HashSet<Transform>();

        foreach (GoalZone zone in FindObjectsByType<GoalZone>())
        {
            Transform goalRoot = zone.transform.parent != null ? zone.transform.parent : zone.transform;

            // One frame and net per goal
            if (done.Add(goalRoot))
                BuildGoal(zone, goalRoot, frame, net);
        }
    }

    // White posts and crossbar where the real ones are, a frame behind and
    // a net. The original posts keep their colliders and stop being drawn.
    void BuildGoal(GoalZone zone, Transform goalRoot, Material frameMaterial, Material netMaterial)
    {
        Collider trigger = zone.GetComponent<Collider>();

        List<Bounds> posts = new List<Bounds>();
        List<Renderer> oldParts = new List<Renderer>();
        Bounds crossbar = default;
        bool foundCrossbar = false;

        foreach (Collider part in goalRoot.GetComponentsInChildren<Collider>())
        {
            if (part.isTrigger)
                continue;

            Bounds bounds = part.bounds;
            float across = Mathf.Max(bounds.size.x, bounds.size.z);

            if (bounds.size.y > across * 3f)
            {
                posts.Add(bounds);
            }
            else if (across > bounds.size.y * 3f)
            {
                crossbar = bounds;
                foundCrossbar = true;
            }
            else
            {
                continue;
            }

            Renderer partRenderer = part.GetComponent<Renderer>();

            if (partRenderer != null)
                oldParts.Add(partRenderer);
        }

        // Not a goal shape this code understands: leave it as it is
        if (trigger == null || posts.Count != 2)
            return;

        foreach (Renderer oldPart in oldParts)
            oldPart.enabled = false;

        float lineX = (posts[0].center.x + posts[1].center.x) * 0.5f;
        float zA = Mathf.Min(posts[0].center.z, posts[1].center.z);
        float zB = Mathf.Max(posts[0].center.z, posts[1].center.z);

        float height =
            foundCrossbar
            ? crossbar.center.y
            : Mathf.Max(posts[0].max.y, posts[1].max.y);

        float thickness = Mathf.Min(posts[0].size.x, posts[0].size.z);
        float postRadius = Mathf.Max(0.035f, thickness * 0.5f + 0.01f);
        float backRadius = postRadius * 0.75f;

        // The net goes back from the goal line, away from the pitch
        float inward = Mathf.Sign(trigger.bounds.center.x - lineX);
        float backX = lineX + inward * netDepth;
        float backHeight = height * 0.7f;
        const float ground = 0.02f;

        // ---- Frame ----
        MeshBuilder frame = new MeshBuilder();

        // Posts and crossbar
        frame.Bar(new Vector3(lineX, 0f, zA), new Vector3(lineX, height + postRadius, zA), postRadius);
        frame.Bar(new Vector3(lineX, 0f, zB), new Vector3(lineX, height + postRadius, zB), postRadius);
        frame.Bar(new Vector3(lineX, height, zA), new Vector3(lineX, height, zB), postRadius);

        // The frame behind that holds the net
        frame.Bar(new Vector3(backX, 0f, zA), new Vector3(backX, backHeight, zA), backRadius);
        frame.Bar(new Vector3(backX, 0f, zB), new Vector3(backX, backHeight, zB), backRadius);
        frame.Bar(new Vector3(backX, backHeight, zA), new Vector3(backX, backHeight, zB), backRadius);
        frame.Bar(new Vector3(lineX, height, zA), new Vector3(backX, backHeight, zA), backRadius);
        frame.Bar(new Vector3(lineX, height, zB), new Vector3(backX, backHeight, zB), backRadius);
        frame.Bar(new Vector3(lineX, ground, zA), new Vector3(backX, ground, zA), backRadius);
        frame.Bar(new Vector3(lineX, ground, zB), new Vector3(backX, ground, zB), backRadius);
        frame.Bar(new Vector3(backX, ground, zA), new Vector3(backX, ground, zB), backRadius);

        AddObject("Goal Frame", frame.ToMesh("Goal Frame", made), frameMaterial, true);

        // ---- Net ----
        // Flat panels (the two sides, the top and the back) with squares of
        // net tiled across them. Each panel holds a whole number of squares,
        // so its edge strings sit under the frame.
        float width = zB - zA;
        float rise = backHeight - ground;
        float slope = Vector2.Distance(new Vector2(lineX, height), new Vector2(backX, backHeight));

        float squareAcross = width / Mathf.Max(2, Mathf.RoundToInt(width / NetGap));
        float squareDeep = netDepth / Mathf.Max(2, Mathf.RoundToInt(netDepth / NetGap));
        float squareUp = rise / Mathf.Max(2, Mathf.RoundToInt(rise / NetGap));
        float squareDown = slope / Mathf.Max(2, Mathf.RoundToInt(slope / NetGap));

        Vector3 intoGoal = new Vector3(inward, 0f, 0f);
        Vector3 downTop = new Vector3(backX - lineX, backHeight - height, 0f).normalized;

        NetBuilder net = new NetBuilder(netColour);

        // Back
        net.Panel(
            new Vector3(backX, ground, zA), new Vector3(backX, ground, zB),
            new Vector3(backX, backHeight, zB), new Vector3(backX, backHeight, zA),
            Vector3.forward, squareAcross, Vector3.up, squareUp);

        // Top, sloping down from the crossbar to the back of the frame
        net.Panel(
            new Vector3(lineX, height, zA), new Vector3(lineX, height, zB),
            new Vector3(backX, backHeight, zB), new Vector3(backX, backHeight, zA),
            Vector3.forward, squareAcross, downTop, squareDown);

        // Sides
        foreach (float z in new[] { zA, zB })
        {
            net.Panel(
                new Vector3(lineX, ground, z), new Vector3(backX, ground, z),
                new Vector3(backX, backHeight, z), new Vector3(lineX, height, z),
                intoGoal, squareDeep, Vector3.up, squareUp);
        }

        AddObject("Goal Net", net.ToMesh("Goal Net", made), netMaterial, false);
    }

    // ---------------- Materials ----------------

    // New lit materials copy the plates' material, so they use a shader
    // that's certain to be in the game
    static Material FindPlateMaterial()
    {
        foreach (PlayerFlick player in FindObjectsByType<PlayerFlick>())
        {
            Renderer plate = player.GetComponent<Renderer>();

            if (plate != null && plate.sharedMaterial != null)
                return plate.sharedMaterial;
        }

        return null;
    }

    Material LitMaterial(string name, Color colour, Texture texture, float smoothness)
    {
        Material material;

        if (template != null)
        {
            material = new Material(template);
        }
        else
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");

            if (shader == null)
                return null;

            material = new Material(shader);
        }

        material.name = name;

        if (material.HasProperty("_BaseMap"))
            material.SetTexture("_BaseMap", texture);

        if (material.HasProperty("_MainTex"))
            material.SetTexture("_MainTex", texture);

        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", colour);

        if (material.HasProperty("_Color"))
            material.SetColor("_Color", colour);

        if (material.HasProperty("_Smoothness"))
            material.SetFloat("_Smoothness", smoothness);

        if (material.HasProperty("_Metallic"))
            material.SetFloat("_Metallic", 0f);

        return Remember(material);
    }

    // See-through and soft-edged, for the lines and the net: they stay
    // smooth even though the game has no anti-aliasing. (Sprites/Default
    // is always included in builds.)
    Material SoftMaterial(string name, Texture texture, int queue)
    {
        Shader shader = Shader.Find("Sprites/Default");

        if (shader == null)
            return null;

        Material material = new Material(shader)
        {
            name = name,
            mainTexture = texture,
            renderQueue = queue
        };

        return Remember(material);
    }

    void AddObject(string name, Mesh mesh, Material material, bool castShadows)
    {
        if (mesh == null || material == null)
            return;

        GameObject go = new GameObject(name);
        go.transform.SetParent(dressing, false);

        go.AddComponent<MeshFilter>().sharedMesh = mesh;

        MeshRenderer meshRenderer = go.AddComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = material;
        meshRenderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
    }

    T Remember<T>(T thing) where T : Object
    {
        if (thing != null)
            made.Add(thing);

        return thing;
    }

    // ---------------- Textures ----------------

    // Across a strip: clear at the edges, solid in the middle, with soft
    // ramps between - so lines look smooth up close and fade, rather than
    // break up, far away
    static Texture2D SoftLineTexture()
    {
        const int across = 64;

        Texture2D texture = new Texture2D(4, across, TextureFormat.RGBA32, true)
        {
            name = "Soft Line",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Trilinear,
            anisoLevel = 8
        };

        Color32[] pixels = new Color32[4 * across];

        for (int y = 0; y < across; y++)
        {
            float v = (y + 0.5f) / across;

            float alpha =
                Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.36f, v)) *
                Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.88f, 0.64f, v));

            byte a = (byte)Mathf.RoundToInt(alpha * 255f);

            for (int x = 0; x < 4; x++)
                pixels[y * 4 + x] = new Color32(255, 255, 255, a);
        }

        texture.SetPixels32(pixels);
        texture.Apply(true);

        return texture;
    }

    // One square of net, with a string down the middle each way. It's
    // tiled across the net panels. Far away, its mipmaps blend the strings
    // into a light haze, where thin lines would flicker.
    static Texture2D NetTexture()
    {
        const int size = 64;

        Color32[] pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float alpha = Mathf.Max(NetString(x, size), NetString(y, size));

                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }

        return MakeTexture("Net", size, pixels);
    }

    // How solid the string down the middle is at this texel: about
    // 6 texels wide, with soft edges
    static float NetString(int texel, int size)
    {
        float fromMiddle = Mathf.Abs(texel + 0.5f - size * 0.5f);

        return Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(2f, 4f, fromMiddle));
    }

    // Fine mottled felt in greys (tinted by the felt colour). It tiles.
    static Texture2D FeltTexture()
    {
        const int size = 256;

        System.Random random = new System.Random(5);

        float[] blotches = TileNoise(size, 8, 8, random);
        float[] mottle = TileNoise(size, 32, 32, random);
        float[] fibres = TileNoise(size, 128, 128, random);

        Color32[] pixels = new Color32[size * size];

        for (int i = 0; i < pixels.Length; i++)
        {
            float shade =
                0.93f +
                0.03f * blotches[i] +
                0.035f * mottle[i] +
                0.04f * fibres[i];

            byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(shade * 255f), 0, 255);
            pixels[i] = new Color32(b, b, b, 255);
        }

        return MakeTexture("Felt", size, pixels);
    }

    // Planks of wood running along the table, with grain and joints.
    // In greys, tinted by the wood colour. It tiles.
    static Texture2D WoodTexture()
    {
        const int size = 512;
        const int planks = 4;
        const int plankWidth = size / planks;

        System.Random random = new System.Random(9);

        // Long streaks along the planks, and a gentle wave in the grain
        float[] streaks = TileNoise(size, 3, 48, random);
        float[] wave = TileNoise(size, 2, 6, random);

        float[] plankShade = new float[planks];
        int[] plankJoint = new int[planks];

        for (int p = 0; p < planks; p++)
        {
            plankShade[p] = 0.88f + 0.2f * (float)random.NextDouble();
            plankJoint[p] = random.Next(size);
        }

        Color32[] pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            int plank = y / plankWidth;
            int inPlank = y % plankWidth;

            for (int x = 0; x < size; x++)
            {
                int i = y * size + x;

                float grain = 0.5f + 0.5f * Mathf.Sin(
                    (y / (float)size) * Mathf.PI * 2f * 22f + wave[i] * 5f + streaks[i] * 2.5f);

                float shade =
                    plankShade[plank] *
                    (0.8f + 0.12f * grain + 0.08f * streaks[i]);

                // Dark gaps between planks, and where planks butt together
                bool seam = inPlank < 2;
                bool joint = Mathf.Abs(x - plankJoint[plank]) < 2;

                if (seam || joint)
                    shade *= 0.45f;

                byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(shade * 255f), 0, 255);
                pixels[i] = new Color32(b, b, b, 255);
            }
        }

        return MakeTexture("Wood", size, pixels);
    }

    static Texture2D MakeTexture(string name, int size, Color32[] pixels)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
        {
            name = name,
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Trilinear,
            anisoLevel = 8
        };

        texture.SetPixels32(pixels);
        texture.Apply(true);

        return texture;
    }

    // Smooth random values (-1 to 1) on a grid of cellsX by cellsY,
    // blended between, wrapping at the edges so the texture tiles
    static float[] TileNoise(int size, int cellsX, int cellsY, System.Random random)
    {
        float[] grid = new float[cellsX * cellsY];

        for (int i = 0; i < grid.Length; i++)
            grid[i] = (float)random.NextDouble() * 2f - 1f;

        float[] result = new float[size * size];

        for (int y = 0; y < size; y++)
        {
            float gy = y * cellsY / (float)size;
            int y0 = Mathf.FloorToInt(gy);
            float ty = Smooth(gy - y0);
            int y1 = (y0 + 1) % cellsY;
            y0 %= cellsY;

            for (int x = 0; x < size; x++)
            {
                float gx = x * cellsX / (float)size;
                int x0 = Mathf.FloorToInt(gx);
                float tx = Smooth(gx - x0);
                int x1 = (x0 + 1) % cellsX;
                x0 %= cellsX;

                float top = Mathf.Lerp(grid[y0 * cellsX + x0], grid[y0 * cellsX + x1], tx);
                float bottom = Mathf.Lerp(grid[y1 * cellsX + x0], grid[y1 * cellsX + x1], tx);

                result[y * size + x] = Mathf.Lerp(top, bottom, ty);
            }
        }

        return result;
    }

    static float Smooth(float t)
    {
        return t * t * (3f - 2f * t);
    }

    // ---------------- Building meshes ----------------

    // Flat pieces (cloth, table) and round bars (goal frames)
    class MeshBuilder
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<int> triangles = new List<int>();

        // A flat rectangle facing up. tile: how often the texture repeats.
        public void Flat(float x0, float x1, float z0, float z1, float y, float tile)
        {
            int start = vertices.Count;

            vertices.Add(new Vector3(x0, y, z0));
            vertices.Add(new Vector3(x1, y, z0));
            vertices.Add(new Vector3(x1, y, z1));
            vertices.Add(new Vector3(x0, y, z1));

            for (int i = 0; i < 4; i++)
            {
                normals.Add(Vector3.up);
                uvs.Add(new Vector2(vertices[start + i].x / tile, vertices[start + i].z / tile));
            }

            // Clockwise seen from above
            triangles.Add(start + 3);
            triangles.Add(start + 2);
            triangles.Add(start + 1);

            triangles.Add(start + 3);
            triangles.Add(start + 1);
            triangles.Add(start);
        }

        // A round bar from one point to another, closed at both ends
        public void Bar(Vector3 from, Vector3 to, float radius)
        {
            const int sides = 10;

            Vector3 axis = (to - from).normalized;

            Vector3 front = Vector3.forward - axis * Vector3.Dot(axis, Vector3.forward);

            if (front.sqrMagnitude < 0.0001f)
                front = Vector3.up - axis * Vector3.Dot(axis, Vector3.up);

            front.Normalize();

            Vector3 across = Vector3.Cross(axis, front);

            // The far end first, so the faces point outwards
            Vector3[] ends = { to, from };

            int start = vertices.Count;

            for (int end = 0; end < 2; end++)
            {
                for (int side = 0; side <= sides; side++)
                {
                    float phi = 2f * Mathf.PI * side / sides;
                    Vector3 outward = across * Mathf.Cos(phi) + front * Mathf.Sin(phi);

                    vertices.Add(ends[end] + outward * radius);
                    normals.Add(outward);
                    uvs.Add(Vector2.zero);
                }
            }

            for (int side = 0; side < sides; side++)
            {
                int upper = start + side;
                int lower = upper + sides + 1;

                triangles.Add(upper);
                triangles.Add(upper + 1);
                triangles.Add(lower + 1);

                triangles.Add(upper);
                triangles.Add(lower + 1);
                triangles.Add(lower);
            }

            Cap(to, axis, across, front, radius, sides, true);
            Cap(from, -axis, across, front, radius, sides, false);
        }

        void Cap(Vector3 centre, Vector3 normal, Vector3 across, Vector3 front, float radius, int sides, bool farEnd)
        {
            int middle = vertices.Count;

            vertices.Add(centre);
            normals.Add(normal);
            uvs.Add(Vector2.zero);

            for (int side = 0; side <= sides; side++)
            {
                float phi = 2f * Mathf.PI * side / sides;

                vertices.Add(centre + (across * Mathf.Cos(phi) + front * Mathf.Sin(phi)) * radius);
                normals.Add(normal);
                uvs.Add(Vector2.zero);
            }

            for (int side = 0; side < sides; side++)
            {
                int a = middle + 1 + side;

                triangles.Add(middle);

                // Clockwise, seen from outside
                if (farEnd)
                {
                    triangles.Add(a + 1);
                    triangles.Add(a);
                }
                else
                {
                    triangles.Add(a);
                    triangles.Add(a + 1);
                }
            }
        }

        public Mesh ToMesh(string name, List<Object> made)
        {
            Mesh mesh = new Mesh { name = name };

            if (vertices.Count > 65000)
                mesh.indexFormat = IndexFormat.UInt32;

            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();

            made.Add(mesh);

            return mesh;
        }
    }

    // The pitch markings: soft-edged strips lying just above the felt
    class LineBuilder
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<Color> colours = new List<Color>();
        private readonly List<int> triangles = new List<int>();

        private readonly float height;
        private readonly float half;
        private readonly float overlap;
        private readonly Color colour;

        // half: half the strip's width. overlap: how far straight lines
        // run past their ends, so corners join up neatly.
        public LineBuilder(float height, float half, float overlap, Color colour)
        {
            this.height = height;
            this.half = half;
            this.overlap = overlap;
            this.colour = colour;
        }

        // A straight line on the pitch, from (x0, z0) to (x1, z1)
        public void Segment(float x0, float z0, float x1, float z1)
        {
            Vector2 a = new Vector2(x0, z0);
            Vector2 b = new Vector2(x1, z1);
            Vector2 along = (b - a).normalized;
            Vector2 side = new Vector2(-along.y, along.x) * half;

            a -= along * overlap;
            b += along * overlap;

            int start = vertices.Count;

            Add(a - side, 0f, 0f);
            Add(a + side, 0f, 1f);
            Add(b - side, 1f, 0f);
            Add(b + side, 1f, 1f);

            Quad(start, start + 1, start + 3, start + 2);
        }

        // Part of a circle; angles in degrees, 0 along +x, 90 along +z
        public void Arc(float x, float z, float radius, float fromDegrees, float toDegrees)
        {
            float span = Mathf.Abs(toDegrees - fromDegrees) * Mathf.Deg2Rad * radius;
            int steps = Mathf.Max(6, Mathf.CeilToInt(span / 0.2f));

            int start = vertices.Count;

            for (int i = 0; i <= steps; i++)
            {
                float angle = Mathf.Lerp(fromDegrees, toDegrees, i / (float)steps) * Mathf.Deg2Rad;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 centre = new Vector2(x, z);

                Add(centre + direction * (radius - half), 0f, 0f);
                Add(centre + direction * (radius + half), 0f, 1f);
            }

            for (int i = 0; i < steps; i++)
            {
                int a = start + i * 2;

                Quad(a, a + 1, a + 3, a + 2);
            }
        }

        // A round spot, solid in the middle with a soft edge
        public void Spot(float x, float z, float radius)
        {
            const int steps = 20;

            int middle = vertices.Count;

            Add(new Vector2(x, z), 0.5f, 0.5f);

            for (int i = 0; i <= steps; i++)
            {
                float angle = 2f * Mathf.PI * i / steps;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

                Add(new Vector2(x, z) + direction * radius * 0.7f, 0.5f, 0.5f);
                Add(new Vector2(x, z) + direction * radius, 0.5f, 0.5f, 0f);
            }

            for (int i = 0; i < steps; i++)
            {
                int inner = middle + 1 + i * 2;

                triangles.Add(middle);
                triangles.Add(inner);
                triangles.Add(inner + 2);

                Quad(inner, inner + 1, inner + 3, inner + 2);
            }
        }

        void Add(Vector2 point, float u, float v, float alpha = 1f)
        {
            vertices.Add(new Vector3(point.x, height, point.y));
            uvs.Add(new Vector2(u, v));

            Color c = colour;
            c.a *= alpha;
            colours.Add(c);
        }

        void Quad(int a, int b, int c, int d)
        {
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);

            triangles.Add(a);
            triangles.Add(c);
            triangles.Add(d);
        }

        public Mesh ToMesh(string name, List<Object> made)
        {
            Mesh mesh = new Mesh { name = name };

            if (vertices.Count > 65000)
                mesh.indexFormat = IndexFormat.UInt32;

            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colours);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();

            made.Add(mesh);

            return mesh;
        }
    }

    // A goal's net: flat see-through panels with the net texture tiled
    // across them (seen from both sides)
    class NetBuilder
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<Color> colours = new List<Color>();
        private readonly List<int> triangles = new List<int>();

        private readonly Color colour;

        public NetBuilder(Color colour)
        {
            this.colour = colour;
        }

        // Four corners in order round the edge. The squares, sizeU by
        // sizeV, line up with alongU and alongV, starting at the first
        // corner with a string along both its edges.
        public void Panel(Vector3 a, Vector3 b, Vector3 c, Vector3 d,
            Vector3 alongU, float sizeU, Vector3 alongV, float sizeV)
        {
            int start = vertices.Count;

            foreach (Vector3 corner in new[] { a, b, c, d })
            {
                Vector3 offset = corner - a;

                vertices.Add(corner);
                colours.Add(colour);

                // The texture's strings run down its middle, hence the half
                uvs.Add(new Vector2(
                    Vector3.Dot(offset, alongU) / sizeU + 0.5f,
                    Vector3.Dot(offset, alongV) / sizeV + 0.5f));
            }

            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);

            triangles.Add(start);
            triangles.Add(start + 2);
            triangles.Add(start + 3);
        }

        public Mesh ToMesh(string name, List<Object> made)
        {
            Mesh mesh = new Mesh { name = name };

            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colours);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();

            made.Add(mesh);

            return mesh;
        }
    }
}
