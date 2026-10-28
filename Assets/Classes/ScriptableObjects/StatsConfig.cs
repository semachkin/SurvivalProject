using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "StatsConfig", menuName = "Configs/StatsConfig")]
public class StatsConfig : ScriptableObject
{
    public float startSpeed;
    public float startHealth;
    public float jumpForce;
    public float jumpCooldown;

    public AnimationCurve accelerationCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    public AnimationCurve decelerationCurve = AnimationCurve.EaseInOut(0, 1, 1, 0);

    public float accelerationTime, decelerationTime;
}
