using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
[DisallowMultipleComponent]
public sealed class FarmPlotView : MonoBehaviour
{
    [SerializeField] private VisualCatalog catalog;
    [SerializeField] private FarmPlot plot;
    [SerializeField] private SpriteRenderer pestIndicator;
    private SpriteRenderer target;
    private PlotFeedback feedback;
    private bool wasWatered;
    private bool wasPlanted;

    private void OnEnable()
    {
        if (plot == null)
            plot = GetComponentInParent<FarmPlot>();
        target = GetComponent<SpriteRenderer>();
        if (catalog == null)
            catalog = VisualCatalog.LoadDefault();
        if (plot != null)
            plot.Changed += Refresh;
        feedback = GetComponent<PlotFeedback>();
        if (feedback == null)
            feedback = gameObject.AddComponent<PlotFeedback>();
        RenderState();
    }

    private void OnDisable()
    {
        if (plot != null)
            plot.Changed -= Refresh;
        if (feedback != null)
            feedback.ResetVisual();
        if (target != null)
            target.enabled = false;
        if (pestIndicator != null)
            pestIndicator.enabled = false;
    }

    private void Refresh()
    {
        bool harvested = wasPlanted && plot.IsEmpty;
        bool watered = !wasWatered && plot.IsWatered;
        Sprite previous = target.sprite;
        RenderState();
        if (harvested)
            feedback.Harvest(previous);
        else if (watered)
            feedback.Water();
        else if (previous != target.sprite)
            feedback.ResetVisual();
    }

    private void RenderState()
    {
        wasPlanted = plot != null && plot.IsPlanted;
        wasWatered = wasPlanted && plot.IsWatered;
        Sprite sprite = null;
        if (wasPlanted)
        {
            int days = plot.GrowthDaysCompleted;
            var stage = days == 0 ? VisualCatalog.Stage.Semilla :
                days < plot.Crop.GrowthDays ? VisualCatalog.Stage.Brote : VisualCatalog.Stage.Maduro;
            if (catalog != null)
                sprite = catalog.CropSprite(plot.Crop, stage, plot.Quality, wasWatered);
            if (sprite == null)
                sprite = PlotSprites.Get(stage, wasWatered, plot.Quality);
        }
        target.sprite = sprite;
        target.enabled = sprite != null;
        if (pestIndicator != null && pestIndicator != target)
            pestIndicator.enabled = wasPlanted && plot.HasPests;
    }
}
