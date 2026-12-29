using System;
using System.Collections.Generic;

public static class SatisfactionCalculator
{
    public static float Calculate(RecipeData recipe, CropQuality quality,
        bool usedSpecialMeat, bool usedBloodWine, bool repeatedFromPreviousMonth)
    {
        if (recipe == null)
            throw new ArgumentNullException(nameof(recipe));
        if ((usedSpecialMeat && !recipe.AllowsSpecialMeat) ||
            (usedBloodWine && !recipe.AllowsBloodWine))
            throw new ArgumentException("La receta no admite ese ingrediente prohibido.");

        int qualityBonus = quality switch
        {
            CropQuality.Normal => 0,
            CropQuality.Plata => 10,
            CropQuality.Oro => 20,
            _ => throw new ArgumentOutOfRangeException(nameof(quality))
        };

        var groups = new HashSet<CropGroup>();
        foreach (CropData ingredient in recipe.RequiredIngredients)
        {
            if (ingredient == null)
                throw new ArgumentException("Falta un cultivo en la receta.", nameof(recipe));
            groups.Add(ingredient.Group);
        }

        int variety = Math.Min(20, groups.Count * 5);
        int forbidden = usedSpecialMeat || usedBloodWine ? 25 : 0;
        int total = recipe.BasePoints + qualityBonus + variety + forbidden;
        return repeatedFromPreviousMonth ? total * 7 / 10f : total;
    }
}
