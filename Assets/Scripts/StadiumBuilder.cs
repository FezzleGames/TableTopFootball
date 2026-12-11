using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Builds the home club's ground round the pitch (StadiumModel works out
// the stands, crowd and boards from the club's Ground) and keeps it out
// of the way: a stand the camera has gone behind is hidden, so the pitch
// is never blocked, as in a TV picture from the main stand. MatchManager
// adds this; the menus call Refresh() when the clubs change. Built in
// code, so nothing in the scene changes.
public class StadiumBuilder : MonoBehaviour
{
    public static StadiumBuilder Instance { get; private set; }

    // A ground to play at instead of the home club's own (a neutral one,
    // for a career cup final); null for the home club's
    public static Ground Venue;

    private readonly List<Object> made = new List<Object>();

    // Stands, each with the front line the camera mustn't go behind
    private readonly List<Renderer> hideable = new List<Renderer>();
    private readonly List<Vector3> fronts = new List<Vector3>();
    private readonly List<Vector3> outwards = new List<Vector3>();

    private Transform root;
    private Club builtHome;
    private Club builtAway;
    private Ground builtGround;
    private Material template;
    private Camera view;

    // Static values survive between plays in the editor, so start fresh
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
        Venue = null;
    }

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        Refresh();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        Clear();
    }

    // Builds the home club's ground (or the Venue), unless it's already up
    // with the same two clubs (the visitors' fans are in their colours)
    public void Refresh()
    {
        BallBoundaries lines = BallBoundaries.Instance;

        if (lines == null)
            return;

        Club home = Clubs.ClubOn(Clubs.HomeSide);
        Club away = Clubs.ClubOn(TurnManager.Other(Clubs.HomeSide));

        if (home == null)
            return;

        Show(home, away, Venue);
    }

    // Builds a ground round the pitch for these clubs (the away club can be
    // null: no visiting fans): ground, or the home club's own if that's
    // null. Nothing's done if it's already up.
    public void Show(Club home, Club away, Ground ground = null)
    {
        BallBoundaries lines = BallBoundaries.Instance;

        if (lines == null || home == null)
            return;

        ground = ground ?? home.ground;

        if (root != null && home == builtHome && away == builtAway && ground == builtGround)
            return;

        // The model builds the home club's ground, so for another ground the
        // club's lent it
        Club host =
            ground == home.ground
            ? home
            : new Club(home.name, home.code, home.stars, home.home, home.away, home.badge, ground);

        Clear();
        Build(lines, host, away);

        builtHome = home;
        builtAway = away;
        builtGround = ground;
    }

    void Build(BallBoundaries lines, Club home, Club away)
    {
        float left = Mathf.Min(lines.blueGoalLineX, lines.redGoalLineX);
        float right = Mathf.Max(lines.blueGoalLineX, lines.redGoalLineX);
        float near = Mathf.Min(lines.topTouchlineZ, lines.bottomTouchlineZ);
        float far = Mathf.Max(lines.topTouchlineZ, lines.bottomTouchlineZ);

        PitchBuilder pitch = GetComponent<PitchBuilder>();
        float clothMargin = pitch != null ? pitch.clothMargin : 3.2f;

        StadiumModel model = StadiumModel.Make(home, away, left, right, near, far, clothMargin);

        if (template == null)
            template = FindPlateMaterial();

        Material[] paints = new Material[StadiumModel.PaintCount];
        paints[(int)StadiumModel.Paint.Structure] = LitMaterial("Stand Concrete", model.structureColour, null, 0.15f);
        paints[(int)StadiumModel.Paint.Crowd] = LitMaterial("Home Crowd", Color.white, MakeTexture("Home Crowd", model.crowd, true), 0.05f);
        paints[(int)StadiumModel.Paint.AwayCrowd] = LitMaterial("Away Crowd", Color.white, MakeTexture("Away Crowd", model.awayCrowd, true), 0.05f);
        paints[(int)StadiumModel.Paint.Club] = LitMaterial("Club Colour", model.clubColour, null, 0.3f);
        paints[(int)StadiumModel.Paint.Roof] = LitMaterial("Roof", model.roofColour, null, 0.25f);
        paints[(int)StadiumModel.Paint.Fascia] = LitMaterial("Roof Name", Color.white, MakeTexture("Roof Name", model.fascia, false), 0.3f);
        paints[(int)StadiumModel.Paint.Boards] = LitMaterial("Boards", Color.white, MakeTexture("Boards", model.boards, true), 0.3f);
        paints[(int)StadiumModel.Paint.Lamps] = GlowMaterial("Floodlights", MakeTexture("Floodlights", model.lamps, false));

        root = new GameObject("Stadium").transform;

        foreach (StadiumModel.Piece piece in model.pieces)
            AddPiece(piece, paints);
    }

    void AddPiece(StadiumModel.Piece piece, Material[] paints)
    {
        if (piece.vertices.Count == 0)
            return;

        // Only the paints this piece uses, one submesh each
        List<int> used = new List<int>();

        for (int i = 0; i < StadiumModel.PaintCount; i++)
        {
            if (piece.triangles[i].Count > 0 && paints[i] != null)
                used.Add(i);
        }

        if (used.Count == 0)
            return;

        Mesh mesh = new Mesh { name = piece.name };

        if (piece.vertices.Count > 65000)
            mesh.indexFormat = IndexFormat.UInt32;

        mesh.SetVertices(piece.vertices);
        mesh.SetNormals(piece.normals);
        mesh.SetUVs(0, piece.uvs);
        mesh.subMeshCount = used.Count;

        Material[] materials = new Material[used.Count];

        for (int i = 0; i < used.Count; i++)
        {
            mesh.SetTriangles(piece.triangles[used[i]], i);
            materials[i] = paints[used[i]];
        }

        mesh.RecalculateBounds();
        made.Add(mesh);

        GameObject go = new GameObject(piece.name);
        go.transform.SetParent(root, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;

        // Stands throw no shadows: the pitch stays clear to play on
        MeshRenderer meshRenderer = go.AddComponent<MeshRenderer>();
        meshRenderer.sharedMaterials = materials;
        meshRenderer.shadowCastingMode = ShadowCastingMode.Off;

        if (piece.hideWhenInTheWay)
        {
            hideable.Add(meshRenderer);
            fronts.Add(piece.front);
            outwards.Add(new Vector3(piece.outward.x, 0f, piece.outward.z).normalized);
        }
    }

    void Clear()
    {
        if (root != null)
            Destroy(root.gameObject);

        root = null;
        builtHome = null;
        builtAway = null;
        hideable.Clear();
        fronts.Clear();
        outwards.Clear();

        foreach (Object thing in made)
        {
            if (thing != null)
                Destroy(thing);
        }

        made.Clear();
    }

    // ---------------- Keeping out of the camera's way ----------------

    void LateUpdate()
    {
        if (hideable.Count == 0)
            return;

        if (view == null)
            view = FindView();

        if (view == null)
            return;

        Vector3 eye = view.transform.position;

        // Behind a stand's front line (seen from above): hidden. From in
        // front of every stand, none can come between the camera and the
        // pitch, so the pitch is never blocked.
        for (int i = 0; i < hideable.Count; i++)
        {
            if (hideable[i] == null)
                continue;

            Vector3 offset = eye - fronts[i];
            bool behind = offset.x * outwards[i].x + offset.z * outwards[i].z > 0f;

            hideable[i].enabled = !behind;
        }
    }

    static Camera FindView()
    {
        CameraController controller = FindAnyObjectByType<CameraController>();

        return controller != null ? controller.GetComponent<Camera>() : Camera.main;
    }

    // ---------------- Materials and textures (as PitchBuilder makes them) ----------------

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

        made.Add(material);

        return material;
    }

    // Not lit by the scene, so the floodlights glow (Sprites/Default is
    // always included in builds)
    Material GlowMaterial(string name, Texture texture)
    {
        Shader shader = Shader.Find("Sprites/Default");

        if (shader == null)
            return null;

        Material material = new Material(shader)
        {
            name = name,
            mainTexture = texture
        };

        made.Add(material);

        return material;
    }

    // Mipmapped and smoothly filtered, so the crowd and the lettering fade
    // rather than flicker far away (the game has no anti-aliasing)
    Texture2D MakeTexture(string name, StadiumModel.Picture picture, bool repeat)
    {
        if (picture == null)
            return null;

        Texture2D texture = new Texture2D(picture.width, picture.height, TextureFormat.RGBA32, true)
        {
            name = name,
            wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp,
            filterMode = FilterMode.Trilinear,
            anisoLevel = 8
        };

        texture.SetPixels32(picture.pixels);
        texture.Apply(true, true);

        made.Add(texture);

        return texture;
    }
}
