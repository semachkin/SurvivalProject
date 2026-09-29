using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityExtens;

public class ObjectMaterial : MonoBehaviour
{
    public enum Material
    {
        Default,
        Sand,
        Grass,
        Wood
    }

    public Material value;

    public static readonly Dictionary<MapGenerator.Cell, Material> Cell2Material = new()
    {
        { MapGenerator.Cell.Undefined, Material.Default },
        { MapGenerator.Cell.Ocean, Material.Sand },
        { MapGenerator.Cell.Sand, Material.Sand },
        { MapGenerator.Cell.Grass, Material.Grass },
        { MapGenerator.Cell.Lake, Material.Grass }
    };

    public static Material GetMaterial(Transform obj)
    {
        if (obj.TryGetComponent<ObjectMaterial>(out ObjectMaterial material) || obj.FirstAncestor<ObjectMaterial>(out material))
        {
            return material.value;
        }
        return Material.Default;
    }
}
