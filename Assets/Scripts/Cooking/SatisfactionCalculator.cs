using System;
using System.Collections.Generic;

public static class SatisfactionCalculator
{
    public static float Calculate(RecipeData recipe, CropQuality quality,
        bool usedSpecialMeat, bool usedBloodWine, bool repeatedFromPreviousMonth,
        TimeManager.Month month = TimeManager.Month.Abril)
    {
        if (recipe == null)
            throw new ArgumentNullException(nameof(recipe));
        if ((usedSpecialMeat && !recipe.AllowsSpecialMeat) ||
            (usedBloodWine && !recipe.AllowsBloodWine))
            throw new ArgumentException("La receta no admite ese ingrediente prohibido.");
        return Calculate(recipe, quality, usedSpecialMeat || usedBloodWine, repeatedFromPreviousMonth, month);
    }

    internal static float Calculate(RecipeData recipe, CropQuality quality, bool forbidden, bool repeated,
        TimeManager.Month month)
    {
        var groups = new HashSet<CropGroup>();
        foreach (CropData ingredient in recipe.RequiredIngredients)
        {
            if (ingredient == null)
                throw new ArgumentException("Falta un cultivo en la receta.", nameof(recipe));
            groups.Add(ingredient.Group);
        }

        return Calculate(recipe.BasePoints, quality, groups.Count, forbidden, repeated, month);
    }

    public static float Calculate(int basePoints, CropQuality quality, int distinctGroups,
        bool forbidden, bool repeated, TimeManager.Month month)
    {
        int qualityBonus = quality switch
        {
            CropQuality.Normal => 0,
            CropQuality.Plata => 10,
            CropQuality.Oro => 20,
            _ => throw new ArgumentOutOfRangeException(nameof(quality))
        };
        int variety = Math.Clamp(distinctGroups, 0, 4) * 5;
        int total = basePoints + qualityBonus + variety + (forbidden ? ChapterData.ForbiddenBonus(month) : 0);
        return repeated ? total * (100 - ChapterData.RepeatPercent(month)) / 100f : total;
    }

    // Un bit por capítulo. Repetir antes del cierre tampoco elude la penalización.
    public static bool IsRepeat(int completedMonths, TimeManager.Month month)
    {
        int current = 1 << ((int)month - 1);
        return (completedMonths & (current | (current >> 1))) != 0;
    }
}
