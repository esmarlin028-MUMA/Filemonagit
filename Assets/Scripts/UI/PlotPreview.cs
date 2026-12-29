#if UNITY_EDITOR
using System.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

internal sealed class PlotPreview : MonoBehaviour
{
    private CropData example;

    [MenuItem("Filomena/Probar parcela en MainTest", true)]
    private static bool Available() => Application.isPlaying &&
        SceneManager.GetActiveScene().name == "MainTest" && FindFirstObjectByType<PlotPreview>() == null;

    [MenuItem("Filomena/Probar parcela en MainTest")]
    private static void Preview()
    {
        if (Available())
            new GameObject("Parcela temporal").AddComponent<PlotPreview>();
    }

    private IEnumerator Start()
    {
        example = ScriptableObject.CreateInstance<CropData>();
        var data = new SerializedObject(example);
        data.FindProperty("growthDays").intValue = 2;
        data.ApplyModifiedPropertiesWithoutUndo();
        var plot = gameObject.AddComponent<FarmPlot>();
        plot.enabled = false; // This preview advances independently of the game clock.
        var child = new GameObject("Cultivo");
        child.transform.SetParent(transform, false);
        transform.localScale = Vector3.one * 3;
        child.AddComponent<FarmPlotView>();
        plot.TryPlant(example);
        for (int i = 0; i < 2; i++)
        {
            yield return new WaitForSeconds(1);
            plot.TryWater();
            yield return new WaitForSeconds(1);
            plot.AdvanceDay();
        }
        yield return new WaitForSeconds(1);
        plot.TryHarvest(out _, out _);
        yield return new WaitForSeconds(.5f);
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (example != null)
            Destroy(example);
    }
}
#endif
