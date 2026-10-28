using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Chunks3D;

public class WorldItems : MonoBehaviour
{
    public static Transform SceneTransform;

    public static Chunks<ItemComponent> Chunks;

    public int chunkSize;
    public float garbageCollectPeriod;

    public static void RemoveItem(Transform obj) => WorldItems.Chunks.RemoveItem(obj);

    public static void AddItem(Transform obj)
    {
        if (obj.GetComponent<ItemComponent>() == null) return;

        obj.SetParent(SceneTransform);

        WorldItems.Chunks.AddItem(obj);
    }

    public static ItemComponent FindItem(Vector3 point, float distance)
    {
        return WorldItems.Chunks.FindNearbyTransform(point, distance)?.GetComponent<ItemComponent>();
    }

    void Awake()
    {
        WorldItems.SceneTransform = transform;

        WorldItems.Chunks = new Chunks<ItemComponent>(chunkSize, garbageCollectPeriod, Chunks<ItemComponent>.GarbageCollectMode.Weak);
    }

    void Update()
    {
        Chunks.UpdateGCTimer();
    }
}
