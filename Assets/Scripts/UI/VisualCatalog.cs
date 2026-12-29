using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Filomena/Catálogo visual", fileName = "VisualCatalog")]
public sealed class VisualCatalog : ScriptableObject
{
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
