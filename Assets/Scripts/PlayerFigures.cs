using System.Collections.Generic;
using UnityEngine;

// Stands a little footballer on every plate, in the kit of the club playing
// on that side (see Clubs), and colours the plates to match: the shirt
// colour for outfield players, the keeper's own colour for keepers. Made in
// code (MatchManager adds this), so nothing needs adding to the scene.
// ApplyKits() dresses everyone again, e.g. when a club is changed on the
// setup screen.
public class PlayerFigures : MonoBehaviour
{
    public static PlayerFigures Instance { get; private set; }

    [Header("Size")]
    [Tooltip("How tall a figure is, compared with the width of its plate")]
    public float heightToPlateWidth = 1.3f;

    // Every player gets their own look (the same every match)
    private static readonly Color[] SkinTones =
    {
        new Color(0.96f, 0.8f, 0.69f, 1f),
        new Color(0.87f, 0.67f, 0.52f, 1f),
        new Color(0.69f, 0.48f, 0.33f, 1f),
        new Color(0.45f, 0.3f, 0.2f, 1f)
    };

    private static readonly Color[] HairColours =
    {
        new Color(0.08f, 0.06f, 0.05f, 1f),
        new Color(0.22f, 0.13f, 0.07f, 1f),
        new Color(0.4f, 0.25f, 0.12f, 1f),
        new Color(0.86f, 0.7f, 0.4f, 1f),
        new Color(0.7f, 0.32f, 0.12f, 1f)
    };

    private static readonly Color BootColour = new Color(0.05f, 0.05f, 0.05f, 1f);

    // One player's plate and figure
    private class Player
    {
        public PlayerFlick flick;
        public TeamTagging.Team side;
        public bool keeper;
        public int look;
        public Renderer plate;
        public Renderer figure;
    }

    private readonly List<Player> players = new List<Player>();

    private Mesh mesh;
    private Material template;

    // Shared by everyone wearing the same colour or the same shirt
    private readonly Dictionary<Color, Material> plain = new Dictionary<Color, Material>();
    private readonly Dictionary<string, Material> patterned = new Dictionary<string, Material>();
    private readonly List<Texture2D> textures = new List<Texture2D>();

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        mesh = FigureMesh.Build();

        foreach (PlayerFlick flick in FindObjectsByType<PlayerFlick>())
            AddFigure(flick);

        ApplyKits();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        if (mesh != null)
            Destroy(mesh);

        foreach (Material material in plain.Values)
        {
            if (material != null)
                Destroy(material);
        }

        foreach (Material material in patterned.Values)
        {
            if (material != null)
                Destroy(material);
        }

        foreach (Texture2D texture in textures)
        {
            if (texture != null)
                Destroy(texture);
        }
    }

    // Dresses every figure and colours every plate for the clubs playing
    public void ApplyKits()
    {
        foreach (Player player in players)
        {
            if (player.flick == null)
                continue;

            Material[] kit = KitFor(player);

            if (kit == null)
                continue;

            if (player.figure != null)
                player.figure.sharedMaterials = kit;

            Color plateColour =
                player.keeper
                ? Clubs.KeeperColourOn(player.side)
                : Clubs.KitOn(player.side).shirt;

            Material plateMaterial = Plain(plateColour);

            if (player.plate != null && plateMaterial != null)
                player.plate.sharedMaterial = plateMaterial;
        }
    }

    void AddFigure(PlayerFlick flick)
    {
        TeamTagging teamTag = flick.GetComponent<TeamTagging>();

        if (teamTag == null)
            return;

        // New materials copy the plates' material, so they use a shader
        // that's certain to be in the game
        Renderer plateRenderer = flick.GetComponent<Renderer>();

        if (template == null && plateRenderer != null)
            template = plateRenderer.sharedMaterial;

        Player player = new Player
        {
            flick = flick,
            side = teamTag.team,
            keeper = flick.GetComponent<GoalkeeperController>() != null,
            look = LookFor(flick.name),
            plate = plateRenderer
        };

        Material[] kit = KitFor(player);

        if (kit == null)
            return;

        // The top of the plate, and how wide it is
        MeshFilter plateMesh = flick.GetComponent<MeshFilter>();

        Bounds bounds =
            plateMesh != null && plateMesh.sharedMesh != null
            ? plateMesh.sharedMesh.bounds
            : new Bounds(Vector3.zero, new Vector3(1f, 2f, 1f));

        Vector3 plateTop = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);

        float plateWidth = bounds.size.x * Mathf.Abs(flick.transform.lossyScale.x);
        float scale = heightToPlateWidth * plateWidth / FigureMesh.Height;

        PlayerFigure figure = PlayerFigure.Attach(
            flick.transform,
            mesh,
            kit,
            plateTop,
            scale,
            FacingFor(teamTag.team));

        player.figure = figure.GetComponent<Renderer>();

        players.Add(player);
    }

    // The materials for one figure, slot by slot (see FigureMesh)
    Material[] KitFor(Player player)
    {
        Kit kit = Clubs.KitOn(player.side);

        Material[] slots = new Material[FigureMesh.SlotCount];

        if (player.keeper)
        {
            // Keepers wear their own colour, with their team's shorts
            Color keeper = Clubs.KeeperColourOn(player.side);

            slots[FigureMesh.Shirt] = Plain(keeper);
            slots[FigureMesh.Sleeves] = Plain(keeper);
            slots[FigureMesh.Shorts] = Plain(kit.shorts);
            slots[FigureMesh.Socks] = Plain(keeper);
        }
        else
        {
            Material shirt = Shirt(kit);

            slots[FigureMesh.Shirt] = shirt;
            slots[FigureMesh.Sleeves] = kit.sleeves.HasValue ? Plain(kit.sleeves.Value) : shirt;
            slots[FigureMesh.Shorts] = Plain(kit.shorts);
            slots[FigureMesh.Socks] = Plain(kit.socks);
        }

        slots[FigureMesh.Skin] = Plain(SkinTones[player.look % SkinTones.Length]);
        slots[FigureMesh.Hair] = Plain(HairColours[player.look / 7 % HairColours.Length]);
        slots[FigureMesh.Boots] = Plain(BootColour);

        foreach (Material material in slots)
        {
            if (material == null)
                return null;
        }

        return slots;
    }

    // Each team faces the goal it attacks (Blue defends the goal at -X)
    static Quaternion FacingFor(TeamTagging.Team team)
    {
        bool attackPlusX = team == TeamTagging.Team.Blue;

        BallBoundaries lines = BallBoundaries.Instance;

        if (lines != null && lines.blueGoalLineX > lines.redGoalLineX)
            attackPlusX = !attackPlusX;

        return Quaternion.Euler(0f, attackPlusX ? 90f : -90f, 0f);
    }

    // A number from the player's name, to pick their skin and hair
    static int LookFor(string name)
    {
        int hash = 17;

        foreach (char c in name)
            hash = hash * 31 + c;

        return hash & 0x7fffffff;
    }

    // ---------------- Materials ----------------

    // One material per colour, shared by every figure and plate that uses it
    Material Plain(Color colour)
    {
        if (plain.TryGetValue(colour, out Material existing))
            return existing;

        Material material = NewMaterial(
            "Kit " + ColorUtility.ToHtmlStringRGB(colour), colour, null);

        if (material != null)
            plain[colour] = material;

        return material;
    }

    // A plain shirt, or one with stripes, hoops or halves
    Material Shirt(Kit kit)
    {
        if (kit.pattern == KitPattern.Plain)
            return Plain(kit.shirt);

        string key =
            kit.pattern + " " +
            ColorUtility.ToHtmlStringRGB(kit.shirt) + " " +
            ColorUtility.ToHtmlStringRGB(kit.second);

        if (patterned.TryGetValue(key, out Material existing))
            return existing;

        Texture2D texture = PatternTexture(kit);
        textures.Add(texture);

        Material material = NewMaterial("Shirt " + key, Color.white, texture);

        if (material != null)
            patterned[key] = material;

        return material;
    }

    Material NewMaterial(string name, Color colour, Texture texture)
    {
        Material material;

        if (template != null)
        {
            material = new Material(template);
        }
        else
        {
            Shader shader =
                Shader.Find("Universal Render Pipeline/Lit") ??
                Shader.Find("Standard");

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

        // Painted plastic
        if (material.HasProperty("_Smoothness"))
            material.SetFloat("_Smoothness", 0.35f);

        if (material.HasProperty("_Metallic"))
            material.SetFloat("_Metallic", 0f);

        return material;
    }

    // A shirt's pattern, laid out as FigureMesh maps shirts: u across the
    // body from side to side, v up from the waist to the shoulders
    static Texture2D PatternTexture(Kit kit)
    {
        const int width = 64;
        const int height = 32;

        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, true)
        {
            name = "Shirt " + kit.pattern,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        Color32 main = kit.shirt;
        Color32 second = kit.second;
        Color32[] pixels = new Color32[width * height];

        for (int y = 0; y < height; y++)
        {
            float v = (y + 0.5f) / height;

            for (int x = 0; x < width; x++)
            {
                float u = (x + 0.5f) / width;

                bool useSecond = false;

                switch (kit.pattern)
                {
                    // About five stripes across the front, the middle one
                    // in the main colour
                    case KitPattern.Stripes:
                        useSecond = Mathf.FloorToInt(u * 8f + 0.5f) % 2 == 1;
                        break;

                    case KitPattern.Hoops:
                        useSecond = Mathf.FloorToInt(v * 6f) % 2 == 1;
                        break;

                    case KitPattern.Halves:
                        useSecond = u >= 0.5f;
                        break;
                }

                pixels[y * width + x] = useSecond ? second : main;
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(true);

        return texture;
    }
}
