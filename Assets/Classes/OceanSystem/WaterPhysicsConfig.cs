using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "WaterPhysics", menuName = "Configs/WaterPhysics")]
public class WaterPhysicsConfig : ScriptableObject
{
    [Range(0, 1)]
    public float Density;
    [Range(0, 100)]
    public float Damping;
    [Range(0, 1)]
    public float Displacement;
    [Range(0, 1)]
    public float inWaterBorder;
}
