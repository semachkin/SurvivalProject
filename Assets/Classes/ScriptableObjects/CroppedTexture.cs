using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;

[CreateAssetMenu(fileName = "CroppedTexture", menuName = "Resources/CroppedTexture", order = 0)]
public class CroppedTexture : ScriptableObject
{
    public Texture2D texture;
    
    public Vector2Int originalSize;
    public Vector2Int offset;
    public Vector2Int nonCompressedSize;
}