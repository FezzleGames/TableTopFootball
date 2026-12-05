using UnityEngine;

public class PitchBoundary : MonoBehaviour
{
    public float minX = -25f;
    public float maxX = 25f;

    public float minZ = -20f;
    public float maxZ = 20f;

    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    void FixedUpdate()
    {
        Vector3 pos = transform.position;

        bool outside = false;

        if (pos.x < minX)
        {
            pos.x = minX;
            outside = true;
        }

        if (pos.x > maxX)
        {
            pos.x = maxX;
            outside = true;
        }

        if (pos.z < minZ)
        {
            pos.z = minZ;
            outside = true;
        }

        if (pos.z > maxZ)
        {
            pos.z = maxZ;
            outside = true;
        }

        if (outside)
        {
            transform.position = pos;

            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }
    }
}