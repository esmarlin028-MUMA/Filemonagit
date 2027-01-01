using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Month = TimeManager.Month;

public sealed class CookingTests
{
    [Test]
    public void ScoresQualityVarietyAndChapterBonuses()
    {
        Assert.AreEqual(30f, SatisfactionCalculator.Calculate(25, CropQuality.Normal, 1, false, false, Month.Abril));
        Assert.AreEqual(45f, SatisfactionCalculator.Calculate(25, CropQuality.Plata, 2, false, false, Month.Julio));
        int[] expected = { 10, 10, 10, 18, 18, 18, 25, 25 };
        for (int i = 0; i < expected.Length; i++)
            Assert.AreEqual(65f + expected[i],
                SatisfactionCalculator.Calculate(25, CropQuality.Oro, 5, true, false, (Month)(i + 1)));
    }

    [Test]
    public void RepeatAppliesOnceToEntireScoreAndRespectsMonthBoundary()
    {
        const int april = 1;
        Assert.IsFalse(SatisfactionCalculator.IsRepeat(0, Month.Abril));
        Assert.IsTrue(SatisfactionCalculator.IsRepeat(april, Month.Abril));
        Assert.IsTrue(SatisfactionCalculator.IsRepeat(april, Month.Mayo));
        Assert.IsFalse(SatisfactionCalculator.IsRepeat(april, Month.Junio));
        Assert.AreEqual(47.6f, SatisfactionCalculator.Calculate(25, CropQuality.Oro, 1, true, true, Month.Julio), .001f);
        Assert.AreEqual(40.8f, SatisfactionCalculator.Calculate(25, CropQuality.Oro, 1, true, true, Month.Agosto), .001f);
    }

    [Test]
    public void ForbiddenDishChargesOnceAndBloodSipDoesNotStack()
    {
        var owner = new GameObject("Prueba de cocina");
        var recipe = ScriptableObject.CreateInstance<RecipeData>();
        try
        {
            var game = owner.AddComponent<GameManager>();
            ChapterLoopTests.Invoke(game, "Awake");
            var kitchen = owner.AddComponent<CookingSessionManager>();
            var refs = new SerializedObject(kitchen);
            refs.FindProperty("stats").objectReferenceValue = game.Stats;
            refs.FindProperty("clock").objectReferenceValue = game.Clock;
            refs.ApplyModifiedPropertiesWithoutUndo();
            ChapterLoopTests.Invoke(kitchen, "Awake");
            var data = new SerializedObject(recipe);
            data.FindProperty("allowsSpecialMeat").boolValue = true;
            data.ApplyModifiedPropertiesWithoutUndo();

            Assert.IsFalse(kitchen.TryStart(recipe, CropQuality.Normal, true));
            Assert.IsTrue(game.TrySacrifice());
            Assert.IsTrue(kitchen.TryStart(recipe, CropQuality.Normal, true));
            Assert.AreEqual(0, game.ForbiddenStock);
            Assert.AreEqual(35, game.Stats.Suspicion);
            Assert.AreEqual(80, game.Stats.Sanity);
            for (int i = 0; i < 3; i++) Assert.IsTrue(kitchen.TryResolvePhase(false));
            Assert.AreEqual(45, game.Stats.Frustration);
            Assert.IsTrue(kitchen.TrySipWine(true));
            Assert.IsFalse(kitchen.TrySipWine(true));
            Assert.AreEqual(1.2f, kitchen.Precision);
            Assert.AreEqual(5, game.Stats.Frustration);
            for (int i = 0; i < 3; i++) Assert.IsTrue(kitchen.TryResolvePhase(true));
            Assert.AreEqual(65, game.Stats.Sanity);
            Assert.AreEqual(35, game.Stats.Suspicion);
            Assert.AreEqual(WaterQuality.Blood, game.Runoff);
            Assert.AreEqual(recipe.BasePoints + 10, game.Score(Month.Abril));
            Assert.IsTrue(kitchen.TryStart(recipe, CropQuality.Normal));
            Assert.AreEqual(1f, kitchen.Precision);
            Assert.IsTrue(kitchen.TryBreathe());
            Assert.AreEqual(0, game.Stats.Frustration);
            Assert.IsFalse(kitchen.TryResolvePhase(true));
        }
        finally
        {
            Object.DestroyImmediate(recipe);
            Object.DestroyImmediate(owner);
        }
    }
}
