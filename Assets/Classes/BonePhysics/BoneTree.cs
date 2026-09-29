using System.Collections;
using System.Collections.Generic;
using UnityEngine;

#nullable enable annotations

public class BoneTree : MonoBehaviour
{
    public BonesPhysic.Bone root;
    public BonePhysicsConfig config;

    [HideInInspector]
    public BoneTreesHub hub;

    public bool Gravity;

    [Range(0, 1)]
    public float influence = 1;

    public bool? Active => hub?.Active;

    void Awake() => root = new BonesPhysic.Bone(transform, this);

    void FixedUpdate()
    {
        if (Active == true)
            BonesPhysic.UpdateBone(root, Time.fixedDeltaTime);
    }
}
