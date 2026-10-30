using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class ShapeKeysDriver : MonoBehaviour
{
    [System.Serializable]
    public class MinMaxRange
    {
        public float Min = 0;
        public float Max = 1;

        public float GetRandom() => Random.Range(Min, Max);
        public float Lerp(float t) => Mathf.Lerp(Min, Max, t);
        public float Normal(float x) => Mathf.Clamp01((x - Min)/(Max - Min));
    }

    [System.Flags]
    public enum Mapping
    {
        Normal = 0,
        Inverse = 1,
        Squared = 2,
        Max = 4,
        Min = 8
    }

    [System.Serializable]
    public class DrivedShapeKey
    {
        public string key;

        [HideInInspector]
        public float value;

        public MinMaxRange driverRange;
        public MinMaxRange range;

        public Mapping mapping;
    }

    [System.Serializable]
    public class ShapeKey
    {
        public MinMaxRange range;
        [Range(0, 1)]
        public float value;
        [HideInInspector]
        public float drivedValue;

        [HideInInspector]
        public float appliedValue;

        public float RangedValue => range.Lerp(value);

        public float Mapped => ShapeKeysDriver.MapValue(this);

        public bool driver;

        public bool changeDriverShape;

        public Mapping mapping;
        
        public List<DrivedShapeKey> drivedShapeKeys;

        public void CalculateDrivedValues()
        {
            foreach (DrivedShapeKey shapeKey in drivedShapeKeys)
            {
                float ranged = shapeKey.range.Lerp(shapeKey.driverRange.Normal(Mapped));

                shapeKey.value = ShapeKeysDriver.MapValue(ranged, shapeKey.mapping, shapeKey.range);
            }
        }
    }

    SkinnedMeshRenderer mesh;

    public bool AlwaysUpdate;

    public ResourcesManager.SyncDictionary<string, ShapeKey> shapeKeys;

    public static float MapValue(float value, Mapping mapping, MinMaxRange range)
    {
        float result = value;

        if (mapping.HasFlag(Mapping.Squared))
        {
            float normal = range.Normal(result);
            result = range.Lerp(normal * normal);
        }
        if (mapping.HasFlag(Mapping.Inverse))
        {
            result = range.Lerp(1 - range.Normal(result));
        }

        return result;
    }
    public static float MapValue(ShapeKey shapeKey)
    {
        Mapping mapping = shapeKey.mapping;
        float result = shapeKey.RangedValue;

        if (mapping == Mapping.Normal)
        {
            return result;
        }

        if (mapping.HasFlag(Mapping.Max))
        {
            result = Mathf.Max(result, shapeKey.drivedValue);
        }
        else if (mapping.HasFlag(Mapping.Min))
        {
            result = Mathf.Min(result, shapeKey.drivedValue);
        }

        return ShapeKeysDriver.MapValue(result, mapping, shapeKey.range);
    }

    public void ApplyKey(ShapeKey shapeKey, string key)
    {
        if (shapeKey.driver)
        {
            shapeKey.CalculateDrivedValues();

            if (shapeKey.changeDriverShape)
            {
                SetBlendShape(key, shapeKey.Mapped);
            }

            foreach (DrivedShapeKey drived in shapeKey.drivedShapeKeys)
            {
                if (shapeKeys.TryGetValue(drived.key, out ShapeKey shapeKeyRef))
                {
                    shapeKeyRef.drivedValue = drived.value;
                    ApplyKey(shapeKeyRef, drived.key);
                }
                else
                {
                    SetBlendShape(drived.key, drived.value);
                }
            }
        }
        else 
        {
            SetBlendShape(key, shapeKey.Mapped);
        }

        shapeKey.appliedValue = shapeKey.value;
    }

    public void SetKey(string key, float value01)
    {
        if (shapeKeys.TryGetValue(key, out ShapeKey shapeKey))
        {
            shapeKey.value = value01;
            ApplyKey(shapeKey, key);
        }
    }

    void SetBlendShape(string name, float value)
    {
        int index = mesh.sharedMesh.GetBlendShapeIndex(name);

        if (index != -1)
            mesh.SetBlendShapeWeight(index, value * 100f);
    }

    void Awake()
    {
        mesh = GetComponent<SkinnedMeshRenderer>();
    }

    public void Update()
    {
        if (AlwaysUpdate)
        {
            foreach (var (key, val) in shapeKeys.dictionary)
            {
                if (val.appliedValue == val.value) continue;

                ApplyKey(val, key);
            }
        }
    }
}
