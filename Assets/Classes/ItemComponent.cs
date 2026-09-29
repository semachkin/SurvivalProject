using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[AddComponentMenu("Engine/Item")]
public class ItemComponent : MonoBehaviour
{
    public string id;
    public string type;
    public uint count = 1;
    public float spawnChance = 1f;

    public ItemComponent(string id, uint count = 1) 
    {
        this.id = id;
        this.count = count;
    }

    public static IEnumerator DestroyItem(ItemComponent item) {
        if (item.spawnChance > 0) {
            item.gameObject.SetActive(false);
            yield return new WaitForSeconds(Random.Range(1, 1/item.spawnChance));
            item.gameObject.SetActive(true);
        } else {
            Destroy(item.gameObject);
        }
    }

    void DeleteItem() => WorldItems.RemoveItem(transform);

    void OnEnable() => WorldItems.AddItem(transform);

    void OnDisable() => DeleteItem();

    void OnDestroy() => DeleteItem();
}