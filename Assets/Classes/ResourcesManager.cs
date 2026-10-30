using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using System;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;

namespace UnityExtens
{
    public static class TransformExtensions
    {
        public static Transform RecursiveFind(this Transform parent, Func<Transform, bool> predicate)
        {
            return parent.GetComponentsInChildren<Transform>(true).FirstOrDefault(predicate);
        }

        public static Transform RecursiveFind(this Transform parent, string name) => parent.RecursiveFind(t => t.name == name);

        public static Transform RecursiveFindTag(this Transform parent, string tag) => parent.RecursiveFind(t => t.CompareTag(tag));

        public static Transform RecursiveFind<T>(this Transform parent) => parent.RecursiveFind(t => t.TryGetComponent<T>(out _));


        public static List<Transform> GetDescendants(this Transform parent, Func<Transform, bool> predicate)
        {
            return parent.GetComponentsInChildren<Transform>(true).Where(predicate).ToList();
        }

        public static List<T> GetDescendants<T>(this Transform parent) 
        {
            return parent.GetDescendants(t => t.TryGetComponent<T>(out _)).Select(t => t.GetComponent<T>()).ToList();
        }

        public static List<Transform> GetDescendants(this Transform parent, string name) => parent.GetDescendants(t => t.name == name);

        public static List<Transform> GetDescendantsTag(this Transform parent, string tag) => parent.GetDescendants(t => t.CompareTag(tag));

        public static List<T> GetDescendantsTag<T>(this Transform parent, string tag)
        {
            return parent.GetDescendantsTag(tag).Select(t => t.GetComponent<T>()).ToList();
        }

        public static bool IsDescendantOf(this Transform child, Transform parent) => parent.RecursiveFind(t => t == child) == child;

        public static List<Transform> GetAncestors(this Transform child, int maxAncestors = 0)
        {
            List<Transform> ancestors = new List<Transform>();

            int ancestor = 0;

            while (child.parent != null)
            {
                ancestors.Add(child.parent);
                child = child.parent;

                ancestor++;
                if (ancestor == maxAncestors) break;
            }

            return ancestors;
        }

        public static Transform FirstAncestor(this Transform child, Func<Transform, bool> predicate)
        {
            return child.GetAncestors().FirstOrDefault(predicate);
        }

        public static Transform FirstAncestor(this Transform child, string name) => child.FirstAncestor(t => t.name == name);

        public static Transform FirstAncestor<T>(this Transform child) => child.FirstAncestor(t => t.TryGetComponent<T>(out _));

        public static bool FirstAncestor<T>(this Transform child, out T component) 
        {
            Transform ancestor = child.FirstAncestor(t => t.TryGetComponent<T>(out _));
            if (ancestor != null)
            {
                ancestor.TryGetComponent(out component);
                return true;
            }
            component = default(T);
            return false;
        }
    }

    public static class ColorExtensions
    {
        public static Color RGB(this Color color, float alpha = 1) => new Color(color.r, color.g, color.b, alpha);
    }
}

public class ResourcesManager : MonoBehaviour
{
    public static ResourcesManager Instance;

    [System.Serializable]
    public class SyncDictionary<TKey, TValue> : ISerializationCallbackReceiver
    {
        [System.NonSerialized]
        public Dictionary<TKey, TValue> dictionary = new Dictionary<TKey, TValue>();

        [SerializeField] 
        List<TKey> keys = new List<TKey>();
        [SerializeField] 
        List<TValue> values = new List<TValue>();

        public bool TryGetValue(TKey key, out TValue value) => dictionary.TryGetValue(key, out value);

        public bool ContainsKey(TKey key) => dictionary.ContainsKey(key);

        public virtual void OnBeforeSerialize()
        {
            foreach (var kvp in dictionary)
            {
                if (!keys.Contains(kvp.Key))
                {
                    keys.Add(kvp.Key);
                    values.Add(kvp.Value);
                }
                else
                {
                    values[keys.IndexOf(kvp.Key)] = kvp.Value;
                }
            }
        }

        public virtual void OnAfterDeserialize()
        {
            dictionary = new Dictionary<TKey, TValue>();
            for (int i = 0; i < Mathf.Min(keys.Count, values.Count); i++)
            {
                dictionary[keys[i]] = values[i];
            }
        }
    }

    [System.Serializable]
    public class SoundClips
    {
        public float minPitch;
        public float maxPitch;
        
        public AudioClip[] clips;
    }

    [System.Serializable]
    public class UISounds
    {
        public AudioSource click;
        public AudioSource slide;
    }

    public GlobalConfig globalConfig;
    public StatsConfig statsConfig;

    public Material invisibleMaterial;

    public ComputeShader UVAtlasComputeShader;

    public GameObject characterSounds;

    public GameObject characterEditorScene;

    public SyncDictionary<Character.CharacterDescription.Gender, SyncDictionary<Character.CharacterDescription.Race, GameObject>> CharactersModels;

    public Dictionary<string, ClothObject> ClothObjects = new();

    public Dictionary<Character.CharacterDescription.Gender, List<HairObject>> Hairs = new();

    public Dictionary<CraftRecipe.CraftType, List<CraftRecipe>> CraftRecipes = new();

    public SyncDictionary<ObjectMaterial.Material, SoundClips> FootstepsAudioClips;

    [HideInInspector]
    public List<IResourceLocation> pupilsTextures = new();
    [HideInInspector]
    public List<IResourceLocation> faceMakeupTextures = new();
    [HideInInspector]
    public List<IResourceLocation> nailsTextures = new();
    [HideInInspector]
    public List<IResourceLocation> bodyTatsTextures = new();

    public UISounds uiSounds;

    public SoundClips WaterSplashSounds;
    
    void Awake()
    {
        ResourcesManager.Instance = this;

        LoadHairs();
        LoadCraftRecipes();
        LoadClothObjects();

        LoadAddressablesCategory("pupils", pupilsTextures);
        LoadAddressablesCategory("facemakeup", faceMakeupTextures);
        LoadAddressablesCategory("nails", nailsTextures);
        LoadAddressablesCategory("bodytats", bodyTatsTextures);

        print("Load resources");
    }

    void LoadAddressablesCategory(string label, List<IResourceLocation> targetList)
    {
        Addressables.LoadResourceLocationsAsync(label).Completed += handle =>
        {
            if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
            {
                foreach (var location in handle.Result)
                {
                    targetList.Add(location);
                }
                Debug.Log($"Категория {label} успешно заполнена. Найдено: {targetList.Count}");
            }
            Addressables.Release(handle);
        };
    }

    void LoadHairs()
    {
        HairObject[] hairs = Resources.LoadAll<HairObject>("Hairs");

        foreach (HairObject hair in hairs)
        {
            if (!Hairs.ContainsKey(hair.gender))
                Hairs[hair.gender] = new List<HairObject>();

            List<HairObject> list = Hairs[hair.gender] ;

            list.Add(hair);
        }
    }

    void LoadCraftRecipes()
    {
        CraftRecipe[] recipes = Resources.LoadAll<CraftRecipe>("Recipes");

        foreach (CraftRecipe recipe in recipes)
        {
            if (!CraftRecipes.ContainsKey(recipe.craftType))
                CraftRecipes[recipe.craftType] = new List<CraftRecipe>();

            List<CraftRecipe> list = CraftRecipes[recipe.craftType];

            list.Add(recipe);
        }
    }

    void LoadClothObjects()
    {
        ClothObject[] clothObjects = Resources.LoadAll<ClothObject>("ClothObjects");

        foreach (ClothObject clothObject in clothObjects)
        {
            if (!ClothObjects.ContainsKey(clothObject.id))
            {
                ClothObjects.Add(clothObject.id, clothObject);
            }
        }
    }
}
