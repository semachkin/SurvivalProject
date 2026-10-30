using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;

[CreateAssetMenu(fileName = "ClothObject", menuName = "Resources/ClothObject", order = 0)]
public class ClothObject : ScriptableObject
{
    [System.Serializable]
    public class BodyBoneTreeModifier
    {
        public string boneTree;

        [Range(0, 2)]
        public float factor = 1;
    }

    public AssetReferenceGameObject assetReference;
    public string id;

    public BodyBoneTreeModifier[] boneTreeModifiers;

    public enum ClothType
    {
        Other,
        Heels
    }

    public ClothType type;

    public float heelsHeight;
}
