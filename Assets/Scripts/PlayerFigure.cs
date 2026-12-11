using System.Collections.Generic;
using UnityEngine;

// The figure standing on one plate (made by PlayerFigures). It's only for
// show: the plate still does all the physics. Clicking the figure works
// the same as clicking its plate. Each figure turns with its plate when
// it's knocked, and faces the goal it attacks again at every kick-off.
public class PlayerFigure : MonoBehaviour
{
    private static readonly List<PlayerFigure> figures = new List<PlayerFigure>();

    private Transform plate;
    private Rigidbody body;
    private Quaternion facing;

    // Static values survive between plays in the editor, so start fresh
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        figures.Clear();
    }

    // Stands a figure on top of a plate. plateTop is in the plate's own
    // space; scale is the figure's size in the world.
    public static PlayerFigure Attach(
        Transform plateTransform,
        Mesh mesh,
        Material[] kit,
        Vector3 plateTop,
        float scale,
        Quaternion facing)
    {
        GameObject go = new GameObject("Figure");
        go.layer = plateTransform.gameObject.layer;

        Transform figureTransform = go.transform;
        figureTransform.SetParent(plateTransform, false);
        figureTransform.localPosition = plateTop;
        figureTransform.localRotation = Quaternion.identity;

        // The plate is squashed flat, so undo its scale or the figure
        // would be squashed too
        Vector3 plateScale = plateTransform.lossyScale;

        figureTransform.localScale = new Vector3(
            scale / plateScale.x,
            scale / plateScale.y,
            scale / plateScale.z);

        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = kit;

        // Somewhere to click. A trigger, so it never bumps into anything.
        CapsuleCollider clickArea = go.AddComponent<CapsuleCollider>();
        clickArea.isTrigger = true;
        clickArea.direction = 1;
        clickArea.center = new Vector3(0f, FigureMesh.Height * 0.5f, 0f);
        clickArea.height = FigureMesh.Height;
        clickArea.radius = 0.2f;

        PlayerFigure figure = go.AddComponent<PlayerFigure>();
        figure.plate = plateTransform;
        figure.body = plateTransform.GetComponent<Rigidbody>();
        figure.facing = facing;
        figure.FaceForward();

        return figure;
    }

    // Everyone faces the goal they attack again (each kick-off)
    public static void FaceAllForward()
    {
        foreach (PlayerFigure figure in figures)
            figure.FaceForward();
    }

    public void FaceForward()
    {
        if (plate == null)
            return;

        if (body != null && !body.isKinematic)
            body.angularVelocity = Vector3.zero;

        // The plate is round, so turning it changes nothing but the
        // way the figure faces
        plate.rotation = facing;
    }

    void OnEnable()
    {
        figures.Add(this);
    }

    void OnDisable()
    {
        figures.Remove(this);
    }

    // Unity may send the click to the figure rather than the plate, so
    // pass it on to the plate's own scripts (flicking, dragging, keeper)
    void OnMouseDown()
    {
        PassToPlate("OnMouseDown");
    }

    void OnMouseDrag()
    {
        PassToPlate("OnMouseDrag");
    }

    void OnMouseUp()
    {
        PassToPlate("OnMouseUp");
    }

    void OnMouseUpAsButton()
    {
        PassToPlate("OnMouseUpAsButton");
    }

    void PassToPlate(string message)
    {
        if (plate != null)
            plate.SendMessage(message, SendMessageOptions.DontRequireReceiver);
    }
}
