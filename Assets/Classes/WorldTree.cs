using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WorldTree : MonoBehaviour
{
    public enum WoodType
    {
        Classic,
        Tropic
    };

    public GameObject tree;
    public GameObject treeTop;

    public WoodType woodType;

    public void Cut(Character actor)
    {
        string woodId = woodType switch
        {
            WoodType.Tropic => "wood_02",
            _ => "wood_01"
        };

        int count = UnityEngine.Random.Range(10, 16);

        actor.AddToInventoryItems(new ItemComponent(woodId, (uint)count));
    }



    void Awake() 
    {
        transform.SetParent(GameObject.FindWithTag("WorldTrees").transform);
    }
}
