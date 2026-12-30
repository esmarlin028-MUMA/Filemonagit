using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UObject = UnityEngine.Object;

// Bakes the existing procedural countryside once, using persistent sprite and tile sub-assets.
[InitializeOnLoad]
public static class CountrysideSceneBaker
{
    private const string ScenePath = "Assets/Filemonasave.unity";
    private const string AssetPath = "Assets/Art/Sprites/Resources/CountrysideGenerated.asset";

    static CountrysideSceneBaker()
    {
        EditorApplication.delayCall += BakeIfMissing;
    }

    [MenuItem("Filomena/Ensamblar campiña en escena")]
    private static void BakeIfMissing()
    {
        EditorApplication.delayCall -= BakeIfMissing;
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
            AssetDatabase.LoadAssetAtPath<UObject>(AssetPath) != null)
            return;

        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool openedHere = !scene.isLoaded;
        if (openedHere)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        else if (scene.isDirty)
        {
            Debug.LogWarning("La escena Filemonasave tiene cambios sin guardar. Guarda la escena y usa Filomena > Ensamblar campiña en escena.");
            return;
        }

        GameObject root = null;
        bool createdAsset = false;
        try
        {
            Camera camera = null;
            PlayerController2D player = null;
            foreach (var item in scene.GetRootGameObjects())
            {
                if (item.TryGetComponent(out CountrysideMap _))
                    return;
                if (item.CompareTag("MainCamera"))
                    camera = item.GetComponent<Camera>();
                if (item.TryGetComponent(out PlayerController2D controller))
                    player = controller;
            }
            if (camera == null || player == null)
                throw new InvalidOperationException("Filemonasave necesita Main Camera y PlayerController2D.");

            root = new GameObject("Campiña", typeof(Grid), typeof(CountrysideMap));
            SceneManager.MoveGameObjectToScene(root, scene);
            var map = root.GetComponent<CountrysideMap>();
            map.BuildForEditor();

            var catalog = ScriptableObject.CreateInstance<Tile>();
            catalog.name = "Catálogo de la campiña";
            AssetDatabase.CreateAsset(catalog, AssetPath);
            createdAsset = true;
            foreach (var item in map.GeneratedAssets)
                if (item is Sprite)
                    AssetDatabase.AddObjectToAsset(item, AssetPath);
            foreach (var item in map.GeneratedAssets)
                if (item is Tile)
                    AssetDatabase.AddObjectToAsset(item, AssetPath);
            AssetDatabase.SaveAssets();
            foreach (var item in map.GeneratedAssets)
                if (!EditorUtility.IsPersistent(item))
                    throw new InvalidOperationException($"No se pudo guardar el recurso {item.name}.");

            map.PrepareEditorPreview(camera, player);
            foreach (var item in scene.GetRootGameObjects())
                if ((item.name == "Cocina" || item.name == "Arbustos") &&
                    item.TryGetComponent(out SpriteRenderer old))
                    old.enabled = false;

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Unity no pudo guardar Filemonasave.unity.");
            Debug.Log("Campiña ensamblada y guardada en Filemonasave.unity.");
        }
        catch (Exception error)
        {
            if (root != null)
                UObject.DestroyImmediate(root);
            if (createdAsset)
                AssetDatabase.DeleteAsset(AssetPath);
            Debug.LogException(error);
        }
        finally
        {
            if (openedHere)
                EditorSceneManager.CloseScene(scene, true);
        }
    }
}
