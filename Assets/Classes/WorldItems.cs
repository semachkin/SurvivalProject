using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class WorldItems : MonoBehaviour
{
    public static Transform SceneTransform;

    public static Dictionary<Vector3Int, Chunk> Chunks;

    public static int ChunkSize => SceneTransform.GetComponent<WorldItems>().chunkSize;

    public int chunkSize;

    public class Chunk
    {
        public List<Transform> items;

        public Chunk()
        {
            items = new List<Transform>();
        }
    }

    public static void RemoveItem(Transform obj)
    {
        Vector3Int chunkPos = Vector3Int.FloorToInt(obj.position/ChunkSize);

        if (!Chunks.ContainsKey(chunkPos)) return;

        Chunk chunk = Chunks[chunkPos];

        chunk.items.Remove(obj);
    }

    public static void AddItem(Transform obj)
    {
        if (obj.GetComponent<ItemComponent>() is null) return;

        obj.SetParent(SceneTransform);

        Vector3Int chunkPos = Vector3Int.FloorToInt(obj.position/ChunkSize);

        if (!Chunks.ContainsKey(chunkPos))
            Chunks.Add(chunkPos, new Chunk());

        Chunk chunk = Chunks[chunkPos];

        chunk.items.Add(obj);
    }

    public static ItemComponent FindItem(Vector3 point, float distance)
    {
        Vector3Int chunkPos = Vector3Int.FloorToInt(point/ChunkSize);

        if (!Chunks.ContainsKey(chunkPos)) return null;

        Chunk chunk = Chunks[chunkPos];

        if (chunk.items.Count > 0)
        {
            Transform[] transforms = chunk.items.OrderBy(x => (x.position - point).magnitude).ToArray();

            if ((transforms[0].position - point).magnitude <= distance)
            {
                return transforms[0].GetComponent<ItemComponent>();
            }

            return null;
        }

        return null;
    }

    void Awake()
    {
        WorldItems.SceneTransform = transform;

        WorldItems.Chunks = new Dictionary<Vector3Int, Chunk>();
    }
}
