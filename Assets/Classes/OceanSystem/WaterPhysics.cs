using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WaterPhysics : MonoBehaviour
{
    public static List<WaterPhysics> objects = new List<WaterPhysics>();

    Rigidbody rb;
    Collider Collider;

    public static float minDistance = 10f;
    public static float maxDistance = 100f;

    public static float Gravity = 9.81f;

    public delegate void StatusDelegate(bool status);

    public event StatusDelegate InWaterChange;

    [HideInInspector]
    public bool inWater;

    public WaterPhysicsConfig config;

    [HideInInspector]
    public float currentHeight;
    [HideInInspector]
    public Vector3 currentNormal;

    void Awake() 
    {
        rb = GetComponent<Rigidbody>();

        TryGetComponent(out Collider);
    }

    void OnDestroy()
    {
        objects.Remove(this);
    }

    void FixedUpdate() 
    {
        bool rendering = objects.Contains(this);

        if (!rendering)
        {
            currentHeight = 0;
            currentNormal = Vector3.up;
        }

        float depth = currentHeight - Collider.bounds.min.y;

        bool InWater = depth > (Collider.bounds.size.y * config.inWaterBorder);

        if (InWater != inWater)
        {
            InWaterChange.Invoke(InWater);
            inWater = InWater;
        }

        if (depth > 0) 
        {
            depth = Mathf.Clamp01(depth);

            float volume = rb.mass / config.Density;

            currentNormal = Vector3.Lerp(currentNormal, Vector3.up, 1 - config.Displacement);

            Vector3 force = currentNormal * depth * volume * Gravity;
            
            float vn = Vector3.Dot(rb.velocity, currentNormal);
            Vector3 dapmingForce = -currentNormal * vn * config.Damping;

            Vector3 dragForce = -rb.velocity * rb.angularDrag;

            force = Vector3.ClampMagnitude(force, volume * Gravity);

            rb.AddForceAtPosition(force + dapmingForce + dragForce, transform.position);
        }

        bool renderStatus;

        if (depth < -1)
        {
            renderStatus = false;
            goto UpdateRendering;
        }

        float distance = (Camera.main.transform.position - transform.position).magnitude;

        if (distance <= minDistance)
        {
            renderStatus = true;
            goto UpdateRendering;
        }

        Vector3 viewportPoint = Camera.main.WorldToViewportPoint(transform.position);

        bool onScreen = viewportPoint.x > 0 && viewportPoint.x < 1 && viewportPoint.y > 0 && viewportPoint.y < 1 && viewportPoint.z < maxDistance;

        renderStatus = onScreen;

        UpdateRendering:

        if (renderStatus && !rendering)
        {
            objects.Add(this);
        }
        else if (!renderStatus && rendering)
        {
            objects.Remove(this);
        }
    }
}
