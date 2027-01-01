using NUnit.Framework;
using UnityEditor;

public sealed class VisualCatalogTests
{
    [Test]
    public void EveryNewSeedHasThreeStagesAndSharesCachedSprites()
    {
        var catalog = VisualCatalog.LoadDefault();
        Assert.IsNotNull(catalog);
        for (int item = CropData.LegacyItemCount; item < CropData.ItemCount; item++)
        {
            int seed = item + 1; // Apple occupies the slot after the five original vegetables.
            string id = CropData.IdFor(item);
            var seedArt = catalog.GrowthIcon(seed, false);
            var sprout = catalog.GrowthIcon(seed, true);
            var plant = catalog.MatureIcon(seed);
            var icon = catalog.ProduceIcon(item);
            Assert.IsTrue(seedArt && sprout && plant && icon, id);
            Assert.AreNotSame(seedArt, sprout, id);
            Assert.AreNotSame(sprout, plant, id);
            Assert.AreSame(plant, catalog.MatureIcon(seed), id);
            bool authored = id is "onion" or "pumpkin";
            foreach (var sprite in new[] { seedArt, sprout, plant, icon })
            {
                Assert.AreEqual(authored, AssetDatabase.Contains(sprite), id);
                if (authored) continue;
                Assert.AreEqual(64f, sprite.rect.width, id);
                Assert.AreEqual(64f, sprite.rect.height, id);
            }
        }
    }
}
