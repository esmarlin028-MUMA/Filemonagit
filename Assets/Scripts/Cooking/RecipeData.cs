using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Filomena/Receta", fileName = "NuevaReceta")]
public sealed class RecipeData : ScriptableObject
{
    [SerializeField] private string recipeName = "";
    [SerializeField, Range(15, 60)] private int basePoints = 15;
    [SerializeField] private CropData[] requiredIngredients = Array.Empty<CropData>();
    [SerializeField] private bool allowsSpecialMeat = false;
    [SerializeField] private bool allowsBloodWine = false;

    public string RecipeName => recipeName;
    public int BasePoints => Mathf.Clamp(basePoints, 15, 60);
    public IReadOnlyList<CropData> RequiredIngredients => requiredIngredients;
    public bool AllowsSpecialMeat => allowsSpecialMeat;
    public bool AllowsBloodWine => allowsBloodWine;
}
