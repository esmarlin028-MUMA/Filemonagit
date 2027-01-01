using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Filomena/Catálogo visual", fileName = "VisualCatalog")]
public sealed class VisualCatalog : ScriptableObject
{
    public enum Stage { Semilla, Brote, Maduro }

    [Serializable]
    private struct CropVariant
    {
        public CropData crop;
        public Stage stage;
        public CropQuality quality;
        public Sprite sprite;
        public Sprite wateredSprite;
    }

    [SerializeField] private CropVariant[] variants = Array.Empty<CropVariant>();
    // Same order as the harvested items in PlayerInventory.
    [SerializeField] private Sprite[] produce = Array.Empty<Sprite>();
    [SerializeField] private Sprite[] seeds = Array.Empty<Sprite>();
    [SerializeField] private Sprite[] sprouts = Array.Empty<Sprite>();
    [Serializable]
    private struct CropArt
    {
        public string id;
        public Sprite seed, sprout, mature, produce;
    }
    [SerializeField] private CropArt[] additional = Array.Empty<CropArt>();
    private readonly Dictionary<(int, Stage), Sprite> generated = new();
    [SerializeField] private Sprite milk;
    [SerializeField] private Sprite apple, appleTree;
    [SerializeField] private Sprite[] berta = Array.Empty<Sprite>(); // Reposo, parpadeo, paso izquierdo y derecho.
    [SerializeField] private Sprite[] udders = Array.Empty<Sprite>();
    [SerializeField] private Sprite milkReady;

    public Sprite MilkIcon => milk;
    public Sprite AppleIcon => apple;
    public Sprite AppleTree => appleTree;
    public Sprite BertaFrame(int index) => berta[index];
    public Sprite Udder(int index) => udders[index];
    public Sprite MilkReady => milkReady;
    public Sprite ProduceIcon(int index) => index >= 0 && index < produce.Length ? produce[index] :
        Extended(index, Stage.Maduro, true);

    public Sprite MatureIcon(int seed) => seed == PlayerInventory.AppleSeed ? appleTree :
        Extended(PlayerInventory.ProduceFromSeed(seed), Stage.Maduro);

    public Sprite GrowthIcon(int index, bool sprout)
    {
        var icons = sprout ? sprouts : seeds;
        return index >= 0 && index < icons.Length ? icons[index] :
            Extended(PlayerInventory.ProduceFromSeed(index), sprout ? Stage.Brote : Stage.Semilla);
    }

    private Sprite Extended(int item, Stage stage, bool icon = false)
    {
        if (item < CropData.LegacyItemCount || item >= CropData.ItemCount) return null;
        string id = CropData.IdFor(item);
        foreach (var art in additional)
        {
            if (art.id != id) continue;
            var sprite = stage == Stage.Semilla ? art.seed : stage == Stage.Brote ? art.sprout :
                icon && art.produce ? art.produce : art.mature;
            if (sprite) return sprite;
        }
        if (!generated.TryGetValue((item, stage), out var image) || !image)
            generated[(item, stage)] = image = PlotSprites.DrawMissing(id, stage);
        return image;
    }

    private void OnDisable()
    {
        foreach (var sprite in generated.Values)
        {
            if (!sprite) continue;
            if (Application.isPlaying)
            {
                Destroy(sprite.texture);
                Destroy(sprite);
            }
            else
            {
                DestroyImmediate(sprite.texture);
                DestroyImmediate(sprite);
            }
        }
        generated.Clear();
    }

    public Sprite CropSprite(CropData crop, Stage stage, CropQuality quality, bool watered = false)
    {
        Sprite normal = null;
        foreach (var variant in variants)
        {
            if (variant.crop != crop || variant.stage != stage)
                continue;
            Sprite sprite = watered && variant.wateredSprite != null ? variant.wateredSprite : variant.sprite;
            if (sprite == null)
                continue;
            if (variant.quality == quality)
                return sprite;
            if (variant.quality == CropQuality.Normal)
                normal = sprite;
        }
        if (normal != null)
            return normal;
        return TryGet(crop, out var visual) ? visual.sprite : null;
    }
    [Serializable]
    public struct Visual
    {
        public Sprite sprite;
        public GameObject prefab;
    }

    [Serializable]
    public struct Entry<T> where T : ScriptableObject
    {
        public T data;
        public Visual visual;
    }

    [SerializeField] private Entry<ChapterData>[] chapters = Array.Empty<Entry<ChapterData>>();
    [SerializeField] private Entry<CropData>[] crops = Array.Empty<Entry<CropData>>();
    [SerializeField] private Entry<RecipeData>[] recipes = Array.Empty<Entry<RecipeData>>();

    public static VisualCatalog LoadDefault() => Resources.Load<VisualCatalog>("VisualCatalog");

    public bool TryGet(ChapterData data, out Visual visual) => Find(chapters, data, out visual);
    public bool TryGet(CropData data, out Visual visual) => Find(crops, data, out visual);
    public bool TryGet(RecipeData data, out Visual visual) => Find(recipes, data, out visual);

    private static bool Find<T>(Entry<T>[] entries, T data, out Visual visual) where T : ScriptableObject
    {
        if (data != null)
        {
            foreach (var entry in entries)
            {
                if (entry.data != data || (entry.visual.sprite == null && entry.visual.prefab == null))
                    continue;

                visual = entry.visual;
                return true;
            }
        }

        visual = default;
        return false;
    }

#if UNITY_EDITOR
    public void SetExamples(Entry<ChapterData> chapter, Entry<CropData> crop, Entry<RecipeData> recipe)
    {
        chapters = new[] { chapter };
        crops = new[] { crop };
        recipes = new[] { recipe };
    }
#endif
}
