using System.Collections.Generic;
using UnityEngine;

// The shape of the little footballers that stand on the plates: a simple
// low-poly figure made of rounded pieces, built in code. Every figure
// shares this one mesh. Each piece belongs to a material slot, so each
// figure can wear its own kit, skin and hair colours.
public static class FigureMesh
{
    // Material slots, in the order a figure's renderer lists them
    public const int Shirt = 0;
    public const int Shorts = 1;
    public const int Socks = 2;
    public const int Skin = 3;
    public const int Hair = 4;
    public const int Boots = 5;
    public const int Sleeves = 6;
    public const int SlotCount = 7;

    // Feet at 0, facing forward (+Z), about this tall to the top of the hair
    public const float Height = 1.01f;

    // Texture layout for patterned shirts: u runs across the body from side
    // to side (sleeve tip to sleeve tip), v up from the waist to the top
    // of the shoulders. Front and back show the same pattern.
    private const float ShirtHalfWidth = 0.25f;
    private const float ShirtBottom = 0.5f;
    private const float ShirtHeight = 0.32f;

    // Ellipsoid: centre x, y, z, then its radii x, y, z.
    // Tube: from x, y, z to x, y, z, then its oval size across (x) and
    // front to back (z) at the start, and the same at the end.
    public static Mesh Build()
    {
        Builder b = new Builder();

        // Boots
        b.Ellipsoid(Boots, -0.06f, 0.03f, 0.025f, 0.042f, 0.032f, 0.07f);
        b.Ellipsoid(Boots, 0.06f, 0.03f, 0.025f, 0.042f, 0.032f, 0.07f);

        // Socks
        b.Tube(Socks, -0.06f, 0.04f, 0f, -0.062f, 0.27f, 0f, 0.04f, 0.04f, 0.047f, 0.047f);
        b.Tube(Socks, 0.06f, 0.04f, 0f, 0.062f, 0.27f, 0f, 0.04f, 0.04f, 0.047f, 0.047f);

        // Knees and thighs
        b.Tube(Skin, -0.062f, 0.26f, 0f, -0.07f, 0.4f, 0f, 0.047f, 0.047f, 0.058f, 0.058f);
        b.Tube(Skin, 0.062f, 0.26f, 0f, 0.07f, 0.4f, 0f, 0.047f, 0.047f, 0.058f, 0.058f);

        // Shorts: a leg each, then the hips
        b.Tube(Shorts, -0.072f, 0.34f, 0f, -0.066f, 0.47f, 0f, 0.074f, 0.076f, 0.08f, 0.086f);
        b.Tube(Shorts, 0.072f, 0.34f, 0f, 0.066f, 0.47f, 0f, 0.074f, 0.076f, 0.08f, 0.086f);
        b.Tube(Shorts, 0f, 0.42f, 0f, 0f, 0.52f, 0f, 0.15f, 0.1f, 0.14f, 0.098f);

        // Shirt, rounded off at the shoulders
        b.Tube(Shirt, 0f, 0.5f, 0f, 0f, 0.78f, 0f, 0.135f, 0.092f, 0.165f, 0.1f);
        b.Ellipsoid(Shirt, 0f, 0.775f, 0f, 0.17f, 0.045f, 0.1f);

        // Sleeves
        b.Tube(Sleeves, -0.155f, 0.77f, 0f, -0.2f, 0.665f, 0f, 0.048f, 0.048f, 0.042f, 0.042f);
        b.Tube(Sleeves, 0.155f, 0.77f, 0f, 0.2f, 0.665f, 0f, 0.048f, 0.048f, 0.042f, 0.042f);

        // Arms and hands
        b.Tube(Skin, -0.198f, 0.67f, 0f, -0.218f, 0.53f, 0.015f, 0.034f, 0.034f, 0.03f, 0.03f);
        b.Tube(Skin, 0.198f, 0.67f, 0f, 0.218f, 0.53f, 0.015f, 0.034f, 0.034f, 0.03f, 0.03f);
        b.Ellipsoid(Skin, -0.22f, 0.51f, 0.018f, 0.034f, 0.038f, 0.034f);
        b.Ellipsoid(Skin, 0.22f, 0.51f, 0.018f, 0.034f, 0.038f, 0.034f);

        // Neck and head
        b.Tube(Skin, 0f, 0.77f, 0f, 0f, 0.85f, 0.005f, 0.042f, 0.042f, 0.04f, 0.04f);
        b.Ellipsoid(Skin, 0f, 0.915f, 0.008f, 0.074f, 0.084f, 0.08f);

        // Hair: sits up and back on the head, so the face shows
        b.Ellipsoid(Hair, 0f, 0.94f, -0.01f, 0.079f, 0.07f, 0.083f);

        return b.ToMesh("Footballer");
    }

    class Builder
    {
        // Low-poly, for the retro look
        private const int Sides = 10;
        private const int Rings = 8;

        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<int>[] triangles = new List<int>[SlotCount];

        public Builder()
        {
            for (int i = 0; i < SlotCount; i++)
                triangles[i] = new List<int>();
        }

        // A squashed sphere
        public void Ellipsoid(
            int slot,
            float x, float y, float z,
            float rx, float ry, float rz)
        {
            int start = vertices.Count;

            for (int ring = 0; ring <= Rings; ring++)
            {
                // 0 at the top, PI at the bottom
                float theta = Mathf.PI * ring / Rings;

                for (int side = 0; side <= Sides; side++)
                {
                    float phi = 2f * Mathf.PI * side / Sides;

                    Vector3 unit = new Vector3(
                        Mathf.Sin(theta) * Mathf.Cos(phi),
                        Mathf.Cos(theta),
                        Mathf.Sin(theta) * Mathf.Sin(phi));

                    vertices.Add(new Vector3(
                        x + unit.x * rx,
                        y + unit.y * ry,
                        z + unit.z * rz));

                    normals.Add(new Vector3(
                        unit.x / rx,
                        unit.y / ry,
                        unit.z / rz).normalized);
                }
            }

            for (int ring = 0; ring < Rings; ring++)
            {
                for (int side = 0; side < Sides; side++)
                {
                    int upper = start + ring * (Sides + 1) + side;
                    int lower = upper + Sides + 1;

                    Quad(slot, upper, upper + 1, lower + 1, lower);
                }
            }
        }

        // A tube with oval ends, closed at both ends
        public void Tube(
            int slot,
            float x1, float y1, float z1,
            float x2, float y2, float z2,
            float rx1, float rz1,
            float rx2, float rz2)
        {
            Vector3 from = new Vector3(x1, y1, z1);
            Vector3 to = new Vector3(x2, y2, z2);
            Vector3 axis = (to - from).normalized;

            // Which way is "front" across the tube (forward, unless the
            // tube itself points forward)
            Vector3 front = Vector3.forward - axis * Vector3.Dot(axis, Vector3.forward);

            if (front.sqrMagnitude < 0.0001f)
                front = Vector3.up - axis * Vector3.Dot(axis, Vector3.up);

            front.Normalize();

            Vector3 across = Vector3.Cross(axis, front);

            // The far end first, so the faces point outwards
            Vector3[] centres = { to, from };
            float[] widths = { rx2, rx1 };
            float[] depths = { rz2, rz1 };

            int start = vertices.Count;

            for (int end = 0; end < 2; end++)
            {
                for (int side = 0; side <= Sides; side++)
                {
                    float phi = 2f * Mathf.PI * side / Sides;
                    float cos = Mathf.Cos(phi);
                    float sin = Mathf.Sin(phi);

                    vertices.Add(
                        centres[end] +
                        across * (cos * widths[end]) +
                        front * (sin * depths[end]));

                    normals.Add(
                        (across * (cos / widths[end]) +
                         front * (sin / depths[end])).normalized);
                }
            }

            for (int side = 0; side < Sides; side++)
            {
                int upper = start + side;
                int lower = upper + Sides + 1;

                Quad(slot, upper, upper + 1, lower + 1, lower);
            }

            Cap(slot, to, axis, across, front, rx2, rz2, true);
            Cap(slot, from, -axis, across, front, rx1, rz1, false);
        }

        // A flat oval closing one end of a tube
        void Cap(
            int slot,
            Vector3 centre,
            Vector3 normal,
            Vector3 across,
            Vector3 front,
            float width,
            float depth,
            bool farEnd)
        {
            int middle = vertices.Count;

            vertices.Add(centre);
            normals.Add(normal);

            for (int side = 0; side <= Sides; side++)
            {
                float phi = 2f * Mathf.PI * side / Sides;

                vertices.Add(
                    centre +
                    across * (Mathf.Cos(phi) * width) +
                    front * (Mathf.Sin(phi) * depth));

                normals.Add(normal);
            }

            List<int> list = triangles[slot];

            for (int side = 0; side < Sides; side++)
            {
                int a = middle + 1 + side;

                list.Add(middle);

                // Clockwise, seen from outside
                if (farEnd)
                {
                    list.Add(a + 1);
                    list.Add(a);
                }
                else
                {
                    list.Add(a);
                    list.Add(a + 1);
                }
            }
        }

        // Two triangles, clockwise as seen from outside (Unity's front faces)
        void Quad(int slot, int topLeft, int topRight, int bottomRight, int bottomLeft)
        {
            List<int> list = triangles[slot];

            list.Add(topLeft);
            list.Add(topRight);
            list.Add(bottomRight);

            list.Add(topLeft);
            list.Add(bottomRight);
            list.Add(bottomLeft);
        }

        public Mesh ToMesh(string name)
        {
            Mesh mesh = new Mesh { name = name };

            // Seen from the front (see ShirtHalfWidth), for shirt patterns
            List<Vector2> uvs = new List<Vector2>(vertices.Count);

            foreach (Vector3 vertex in vertices)
            {
                uvs.Add(new Vector2(
                    vertex.x / ShirtHalfWidth * 0.5f + 0.5f,
                    (vertex.y - ShirtBottom) / ShirtHeight));
            }

            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = SlotCount;

            for (int i = 0; i < SlotCount; i++)
                mesh.SetTriangles(triangles[i], i);

            mesh.RecalculateBounds();

            return mesh;
        }
    }
}
