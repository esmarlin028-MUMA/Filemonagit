using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class RecipeCatalogTests
{
    private GameManager game;
    private HouseKitchen kitchen;
    private int[] bag, silver, gold;

    [SetUp]
    public void StartKitchen()
    {
        game = new GameObject("Prueba del recetario").AddComponent<GameManager>();
        ChapterLoopTests.Invoke(game, "Awake");
        bag = new int[CropData.ItemCount];
        silver = new int[bag.Length];
        gold = new int[bag.Length];
        kitchen = (HouseKitchen)System.Activator.CreateInstance(typeof(HouseKitchen),
            BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { bag, game, silver, gold }, null);
    }

    [TearDown]
    public void Dispose() => Object.DestroyImmediate(game.gameObject);

    [Test]
    public void EveryCropHasARecipeAndEveryRecipeProducesExactlyOneDish()
    {
        var names = new HashSet<string>();
        var crops = new HashSet<int>();
        Assert.AreEqual(16, kitchen.RecipeCount);
        for (int recipe = 0; recipe < kitchen.RecipeCount; recipe++)
        {
            Assert.True(names.Add(kitchen.RecipeName(recipe)));
            var ingredients = kitchen.Ingredients(recipe);
            Assert.That(ingredients.Count, Is.InRange(1, 4));
            int raw = 0, retail = 0;
            foreach (int item in ingredients)
            {
                Assert.AreEqual(1, kitchen.Required(recipe, item));
                crops.Add(item);
                bag[item]++;
                raw += CropData.PriceFor(item);
                retail += CropData.ShopPriceFor(item);
            }
            Assert.That(kitchen.Price(recipe), Is.InRange(raw + 1, retail - 1));
            float preview = kitchen.PreviewScore(recipe);
            Assert.True(kitchen.TryStart(recipe));
            Assert.False(kitchen.TryStart(recipe));
            CollectionAssert.AreEqual(new int[bag.Length], bag);
            Serve();
            Assert.AreEqual(preview, kitchen.LastScore);
            Assert.False(kitchen.LastRepeated);
            Assert.AreEqual(1, kitchen.DishCount(recipe));
            Assert.True(kitchen.TryRemoveDish(recipe, 1));
            Assert.False(kitchen.TryRemoveDish(recipe, 1));
        }
        Assert.AreEqual(CropData.ItemCount, crops.Count);
    }

    [Test]
    public void PreviewUsesBothStoresAndWeakestGradeWithoutSpendingOnFailure()
    {
        const int recipe = 11; // Aguacate, arroz, tomate y cilantro. Cuatro grupos.
        var items = kitchen.Ingredients(recipe);
        for (int i = 0; i < 3; i++) bag[items[i]] = gold[items[i]] = 1;
        Assert.True(kitchen.TryStore(items[0]));
        Assert.False(kitchen.TryStart(recipe));
        Assert.AreEqual(1, kitchen.Stored(items[0]));
        Assert.AreEqual(1, bag[items[1]]);
        Assert.AreEqual(1, gold[items[2]]);
        bag[items[3]] = silver[items[3]] = 1;
        Assert.AreEqual(CropQuality.Plata, kitchen.PreviewQuality(recipe));
        float expected = kitchen.Satisfaction(recipe) + 10 + 20;
        Assert.AreEqual(expected, kitchen.PreviewScore(recipe));
        Assert.True(kitchen.TryStart(recipe));
        Assert.AreEqual(expected, kitchen.PreviewScore(recipe));
        Assert.AreEqual(0, kitchen.Stored(items[0]));
        CollectionAssert.AreEqual(new int[bag.Length], gold);
        CollectionAssert.AreEqual(new int[bag.Length], silver);
        Serve();
        Assert.AreEqual(CropQuality.Plata, kitchen.LastQuality);
        foreach (int item in items) bag[item] = 1;
        float next = kitchen.PreviewScore(recipe);
        Assert.AreEqual((kitchen.Satisfaction(recipe) + 20) * .7f, next, .001f);
        Assert.True(kitchen.TryStart(recipe));
        Serve();
        Assert.True(kitchen.LastRepeated);
        Assert.AreEqual(next, kitchen.LastScore);
    }

    [Test]
    public void OldSaveKeepsTheOriginalFourDishesAndClearsNewSlots()
    {
        const int newest = 15;
        foreach (int item in kitchen.Ingredients(newest)) bag[item] = 1;
        Assert.True(kitchen.TryStart(newest));
        Serve();
        Assert.True(kitchen.Repeats(newest));
        var legacy = new HouseKitchen.SaveData
        {
            recipeId = 3, phase = HouseKitchen.Phase.Wash, stored = new int[5],
            dishes = new[] { 3, 1, 0, 2 }, completedMonths = new[] { 1, 1, 0, 1 }
        };
        Assert.True(CanRestore(legacy));
        Restore(legacy);
        Assert.AreEqual("Berenjena rellena", kitchen.RecipeName(kitchen.ActiveRecipe));
        for (int i = 0; i < legacy.dishes.Length; i++)
        {
            Assert.AreEqual(legacy.dishes[i], kitchen.DishCount(i));
            Assert.AreEqual(legacy.completedMonths[i] == 1, kitchen.Repeats(i));
        }
        Assert.AreEqual(0, kitchen.DishCount(newest));
        Assert.False(kitchen.Repeats(newest));
        Serve();
        legacy.recipeId = 5;
        Assert.False(CanRestore(legacy));
        legacy.recipeId = 1;
        legacy.dishes = new int[HouseKitchen.TotalRecipes];
        Assert.False(CanRestore(legacy));
    }

    [Test]
    public void ExpandedRecipeResumesAfterSerializationWithoutChargingAgain()
    {
        int recipe = kitchen.RecipeCount - 1;
        foreach (int item in kitchen.Ingredients(recipe)) bag[item] = gold[item] = 1;
        Assert.True(kitchen.TryStart(recipe));
        var snapshot = (HouseKitchen.SaveData)typeof(HouseKitchen)
            .GetMethod("Capture", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(kitchen, null);
        var saved = JsonUtility.FromJson<HouseKitchen.SaveData>(JsonUtility.ToJson(snapshot));
        Assert.True(kitchen.TryDiscardBatch());
        Assert.True(CanRestore(saved));
        Restore(saved);
        Assert.AreEqual(recipe, kitchen.ActiveRecipe);
        Serve();
        Assert.AreEqual(CropQuality.Oro, kitchen.LastQuality);
        Assert.AreEqual(1, kitchen.DishCount(recipe));
        CollectionAssert.AreEqual(new int[bag.Length], bag);
    }

    private bool CanRestore(HouseKitchen.SaveData data) => (bool)typeof(HouseKitchen)
        .GetMethod("CanRestore", BindingFlags.Static | BindingFlags.NonPublic)
        .Invoke(null, new object[] { data, bag, 100 });

    private void Restore(HouseKitchen.SaveData data) => typeof(HouseKitchen)
        .GetMethod("Restore", BindingFlags.Instance | BindingFlags.NonPublic)
        .Invoke(kitchen, new object[] { data });

    private void Serve()
    {
        Assert.True(kitchen.FinishWashing());
        Assert.True(kitchen.FinishCutting());
        Assert.True(kitchen.FinishBaking());
        Assert.IsNotEmpty(kitchen.FinishServing());
        Assert.IsEmpty(kitchen.FinishServing());
    }
}
