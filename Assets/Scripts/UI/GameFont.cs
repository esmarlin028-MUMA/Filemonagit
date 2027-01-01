using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static class GameFont
{
    private static Font main;
    public static Font Main => main ? main : main = Resources.Load<Font>("Fonts/JollyLodger-Regular");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        SceneManager.sceneLoaded -= ApplyToScene;
        SceneManager.sceneLoaded += ApplyToScene;
    }

    private static void ApplyToScene(Scene scene, LoadSceneMode mode)
    {
        foreach (var root in scene.GetRootGameObjects())
            foreach (var label in root.GetComponentsInChildren<Text>(true))
                label.font = Main;
    }

#if UNITY_EDITOR
    [UnityEditor.InitializeOnLoadMethod]
    private static void SetEditorDefault()
    {
        UnityEditor.ObjectFactory.componentWasAdded += component =>
        {
            if (component is Text label)
                UnityEditor.EditorApplication.delayCall += () =>
                {
                    if (label && label.font != Main)
                    {
                        label.font = Main;
                        UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(label);
                        UnityEditor.EditorUtility.SetDirty(label);
                    }
                };
        };
    }
#endif
}
