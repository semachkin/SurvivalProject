using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "CraftRecipe", menuName = "CraftRecipe")]
public class CraftRecipe : ScriptableObject
{
    [System.Serializable]
    public enum CraftType
    {
        Hand,
        WoodWorkbench
    };

    [System.Serializable]
    public class RecipeElement
    {
        public string[] ids;
        public int count = 1;
    }

    public RecipeElement[] recipe;

    public CraftType craftType;

    public string id;
    public int count = 1;
}
