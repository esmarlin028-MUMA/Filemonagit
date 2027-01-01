using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class CropProgressionTests
{
    private const BindingFlags Internal = BindingFlags.Instance | BindingFlags.NonPublic;

    [Test]
    public void CanonicalCropsHaveUniqueIdsAndLegacySlotsStayInPlace()
    {
        var ids = new HashSet<string>();
        int day = (TimeManager.EndHour - TimeManager.StartHour) * 60;
        for (int item = 0; item < CropData.ItemCount; item++)
        {
            string id = CropData.IdFor(item);
            if (id == null) continue;
            Assert.True(ids.Add(id), id);
            int seed = item >= PlayerInventory.AppleSeed ? item + 1 : item;
            Assert.That(GardenPlots.GrowthMinutes(seed), Is.InRange(day, day * 3), id);
            Assert.AreEqual(0, GardenPlots.GrowthMinutes(seed) % day, id);
            Assert.That(CropData.ShopPriceFor(item), Is.InRange(15, 60), id);
            Assert.AreEqual(3 * CropData.PriceFor(item), CropData.ShopPriceFor(item), id);
        }
        Assert.AreEqual(26, ids.Count);
        Assert.AreEqual("tomato", CropData.IdFor(0));
        Assert.AreEqual("Fresa", CropData.NameFor(4));
        Assert.AreEqual(5, PlayerInventory.AppleSeed);
        Assert.AreEqual(day, GardenPlots.GrowthMinutes(PlayerInventory.AppleSeed));
        Assert.AreEqual("sugarcane", CropData.IdFor(CropData.ItemCount - 1));
    }

    [Test]
    public void SaveValidationAcceptsOldSlotsAndRejectsImpossibleQualityCounts()
    {
        var root = new GameObject("Mochila de prueba", typeof(PlayerInventory), typeof(SpriteRenderer));
        try
        {
            var inventory = root.GetComponent<PlayerInventory>();
            var plots = (GardenPlots)typeof(PlayerInventory).GetField("plots", Internal).GetValue(inventory);
            typeof(GardenPlots).GetMethod("Register", Internal).Invoke(plots, new object[]
                { root.transform, root.GetComponent<SpriteRenderer>(), 0 });
            var saved = new PlayerInventory.SaveData
            {
                equipped = new bool[3], harvested = new Vector2Int[0],
                seeds = new int[6], quantities = new[] { 1, 0, 0, 0, 0 }
            };
            Assert.True(inventory.CanRestore(saved));
            saved.quantities = new int[CropData.ItemCount];
            saved.quantities[0] = 1;
            saved.silver = new int[CropData.ItemCount];
            saved.gold = new int[CropData.ItemCount];
            saved.silver[0] = 1;
            saved.gold[0] = 1;
            Assert.False(inventory.CanRestore(saved));
            saved.kitchen = new HouseKitchen.SaveData { stored = new int[CropData.ItemCount] };
            saved.kitchen.stored[0] = 1;
            Assert.True(inventory.CanRestore(saved));
            saved.gold[0] = int.MaxValue;
            Assert.False(inventory.CanRestore(saved));
        }
        finally { Object.DestroyImmediate(root); }
    }

    [TestCase(TimeManager.Month.Abril, 0, 2)]
    [TestCase(TimeManager.Month.Julio, 1, 1)]
    [TestCase(TimeManager.Month.Julio, 2, 3)]
    public void FourDayCalendarAdvancesOnlyOnceAndKeepsQuality(TimeManager.Month month, int seed, int days)
    {
        var root = new GameObject("Bancal de prueba", typeof(TimeManager), typeof(SpriteRenderer));
        try
        {
            var clock = root.GetComponent<TimeManager>();
            var plant = root.GetComponent<SpriteRenderer>();
            plant.sprite = VisualCatalog.LoadDefault().ProduceIcon(seed);
            var garden = new GardenPlots();
            var plots = typeof(GardenPlots);
            plots.GetMethod("Register", Internal).Invoke(garden, new object[] { root.transform, plant, seed });
            int day = (TimeManager.EndHour - TimeManager.StartHour) * 60;
            var state = new GardenPlots.SaveData { changes = new[]
            {
                new GardenPlots.PlotData { crop = seed, remaining = days * day, quality = CropQuality.Plata }
            }};
            plots.GetMethod("Restore", Internal).Invoke(garden, new object[] { state, null });
            var setClock = typeof(TimeManager).GetMethod("Restore", Internal);
            var refresh = plots.GetMethod("Refresh", Internal);
            var capture = plots.GetMethod("Capture", Internal);
            for (int elapsed = 0; elapsed <= TimeManager.DaysPerMonth; elapsed++)
            {
                bool nextMonth = elapsed == TimeManager.DaysPerMonth;
                setClock.Invoke(clock, new object[] { nextMonth ? month + 1 : month,
                    nextMonth ? 1 : elapsed + 1, TimeManager.StartHour, 0d });
                refresh.Invoke(garden, new object[] { clock });
                refresh.Invoke(garden, new object[] { clock });
                var saved = (GardenPlots.SaveData)capture.Invoke(garden, null);
                Assert.AreEqual(1, saved.changes.Length);
                var bed = saved.changes[0];
                Assert.AreEqual(Mathf.Max(0, days - elapsed) * day, bed.remaining);
                Assert.AreEqual(CropQuality.Plata, bed.quality);
            }
        }
        finally { Object.DestroyImmediate(root); }
    }
}
