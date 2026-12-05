using UnityEngine;
using UnityEngine.Rendering;

// The arrow you see while dragging back on a player: it points where
// the flick will go and grows (green -> yellow -> red) with power.
// Created in code, so nothing needs adding to the scene.
public static class AimGuide
{
    private static LineRenderer line;

    public static void Show(
        Vector3 playerPosition,
        Vector3 direction,
        float strength01)
    {
        if (line == null)
            Create();

        if (line == null)
            return;

        strength01 = Mathf.Clamp01(strength01);

        Vector3 start =
            playerPosition +
            direction * 0.35f +
            Vector3.up * 0.15f;

        Vector3 end =
            start +
            direction * Mathf.Lerp(1f, 6f, strength01);

        line.SetPosition(0, start);
        line.SetPosition(1, end);

        Color colour =
            strength01 < 0.5f
            ? Color.Lerp(Color.green, Color.yellow, strength01 * 2f)
            : Color.Lerp(Color.yellow, Color.red, (strength01 - 0.5f) * 2f);

        line.startColor = colour;
        line.endColor = new Color(colour.r, colour.g, colour.b, 0.5f);

        line.enabled = true;
    }

    public static void Hide()
    {
        if (line != null)
            line.enabled = false;
    }

    static void Create()
    {
        // Always included in builds (see Graphics settings)
        Shader shader = Shader.Find("Sprites/Default");

        if (shader == null)
        {
            Debug.LogWarning("Aim guide: Sprites/Default shader not found");
            return;
        }

        GameObject guide = new GameObject("Aim Guide");

        line = guide.AddComponent<LineRenderer>();
        line.material = new Material(shader);
        line.positionCount = 2;
        line.useWorldSpace = true;
        line.numCapVertices = 4;
        line.widthCurve =
            new AnimationCurve(
                new Keyframe(0f, 0.22f),
                new Keyframe(1f, 0.04f));
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.enabled = false;
    }
}
