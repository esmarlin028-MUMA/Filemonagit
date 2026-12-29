using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
[DisallowMultipleComponent]
public sealed class FarmPlotView : MonoBehaviour
{
    [SerializeField] private VisualCatalog catalog;
    private FarmPlot plot;
    private SpriteRenderer target;

    private void OnEnable()
    {
        plot = GetComponentInParent<FarmPlot>();
        target = GetComponent<SpriteRenderer>();
        if (catalog == null)
            catalog = VisualCatalog.LoadDefault();
        if (plot != null)
            plot.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (plot != null)
            plot.Changed -= Refresh;
        target.enabled = false;
    }

    private void Refresh()
    {
        Sprite sprite = null;
        if (plot != null && plot.IsPlanted && catalog != null)
        {
            int days = plot.GrowthDaysCompleted;
            var stage = days == 0 ? VisualCatalog.Stage.Semilla :
                days < plot.Crop.GrowthDays ? VisualCatalog.Stage.Brote : VisualCatalog.Stage.Maduro;
            sprite = catalog.CropSprite(plot.Crop, stage, plot.Quality);
        }
        target.sprite = sprite;
        target.enabled = sprite != null;
    }
}
