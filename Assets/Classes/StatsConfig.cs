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
}
