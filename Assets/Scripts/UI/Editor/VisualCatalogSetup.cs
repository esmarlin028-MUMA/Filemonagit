using UnityEditor;
using UnityEngine;

internal static class VisualCatalogSetup
{
    private const string Folder = "Assets/UI/Resources";
    private const string Path = Folder + "/VisualCatalog.asset";

    [InitializeOnLoadMethod]
    private static void ScheduleFirstSetup()
    {
        if (!Application.isBatchMode && !AssetDatabase.IsValidFolder(Folder))
            EditorApplication.delayCall += CreateIfMissing;
    }

    [MenuItem("Filomena/Crear catálogo visual de prueba")]
    private static void CreateIfMissing()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || System.IO.File.Exists(Path))
            return;

        var chapter = Example<ChapterData>("Capítulo de prueba", "UISprite");
        var crop = Example<CropData>("Cultivo de prueba", "Knob");
        var recipe = Example<RecipeData>("Receta de prueba", "Background");

        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/UI", "Resources");

        var catalog = ScriptableObject.CreateInstance<VisualCatalog>();
        catalog.SetExamples(chapter, crop, recipe);
        AssetDatabase.CreateAsset(catalog, Path);
        AssetDatabase.AddObjectToAsset(chapter.data, catalog);
        AssetDatabase.AddObjectToAsset(crop.data, catalog);
        AssetDatabase.AddObjectToAsset(recipe.data, catalog);
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssetIfDirty(catalog);
        AssetDatabase.ImportAsset(Path);
    }

    private static VisualCatalog.Entry<T> Example<T>(string label, string icon) where T : ScriptableObject
    {
        var data = ScriptableObject.CreateInstance<T>();
        data.name = label;
        var sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/" + icon + ".psd");
        return new VisualCatalog.Entry<T>
        {
            data = data,
            visual = new VisualCatalog.Visual { sprite = sprite }
        };
    }
}
