using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class ShapeKeysAnimation : MonoBehaviour
{
    ShapeKeysDriver drivers;

    [System.Serializable]
    public struct AnimationValue
    {
        [System.NonSerialized]
        public float lastValue;

        public string key;
        [Range(0,1)]
        public float value;

        public bool Changed => value != lastValue && key != string.Empty;

        public void Apply(ShapeKeysDriver drivers)
        {
            drivers?.SetKey(key, value);
            lastValue = value;
        }
    }

    public AnimationValue animationValue0;
    public AnimationValue animationValue1;
    public AnimationValue animationValue2;
    public AnimationValue animationValue3;

    void Awake()
    {
        drivers = GetComponent<ShapeKeysDriver>();
    }

    void Update()
    {
        if (animationValue0.Changed) animationValue0.Apply(drivers);
        if (animationValue1.Changed) animationValue1.Apply(drivers);
        if (animationValue2.Changed) animationValue2.Apply(drivers);
        if (animationValue3.Changed) animationValue3.Apply(drivers);
    }
}
