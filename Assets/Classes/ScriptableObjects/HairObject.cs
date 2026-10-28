using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;

[CreateAssetMenu(fileName = "HairObject", menuName = "Resources/HairObject", order = 1)]
public class HairObject : ScriptableObject
{
    public AssetReferenceGameObject assetReference;
    public Character.CharacterDescription.Gender gender;
}
