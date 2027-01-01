using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// Uses the slice's assigned volume when present. Its shared asset stays untouched.
[DisallowMultipleComponent]
internal sealed class FrustrationEffects : MonoBehaviour
{
    private Volume effects;
    private VolumeProfile profile;
    private Vignette vignette;
    private ChromaticAberration aberration;
    private DepthOfField blur;
    private ColorAdjustments lighting;
    private RawImage ring;
    private UniversalAdditionalCameraData cameraData;
    private PlayerStats stats;
    private TimeManager clock;
    private bool wasEnabled;

    internal static void Bind(GameManager game, Volume volume = null)
    {
        if (!game.TryGetComponent(out FrustrationEffects view))
            view = game.gameObject.AddComponent<FrustrationEffects>();
        if (volume) view.effects = volume;
    }

    private void Start()
    {
        var camera = Camera.main;
        if (!camera || Application.isBatchMode) return;
        cameraData = camera.GetUniversalAdditionalCameraData();
        wasEnabled = cameraData.renderPostProcessing;
        if (!effects)
        {
            effects = gameObject.AddComponent<Volume>();
            effects.isGlobal = true;
        }
        profile = effects.profile;
        if (!profile.TryGet(out vignette)) vignette = profile.Add<Vignette>();
        if (!profile.TryGet(out aberration)) aberration = profile.Add<ChromaticAberration>();
        if (!profile.TryGet(out blur)) blur = profile.Add<DepthOfField>();
        if (!profile.TryGet(out lighting)) lighting = profile.Add<ColorAdjustments>();
        vignette.color.Override(MenuCanvas.Rgb(0x8E3B52));
        vignette.smoothness.Override(.55f);
        // All the actors are on a single plane. Even transparent tiles that
        // leave the depth buffer clear must receive the same soft focus.
        blur.gaussianStart.Override(0f);
        blur.gaussianEnd.Override(camera.nearClipPlane);
        ring = CreateRing();
        stats = GetComponent<PlayerStats>();
        clock = GetComponent<TimeManager>();
        Subscribe();
    }

    private void OnEnable()
    {
        if (stats) Subscribe();
    }

    private void Subscribe()
    {
        cameraData.renderPostProcessing = true;
        stats.OnFrustrationChanged += Show;
        clock.HourChanged += Daylight;
        Show(stats.Frustration);
        Daylight(clock.Hour);
    }

    private void Daylight(int hour)
    {
        float dusk = clock.Phase == TimeManager.DayPhase.Noche ? Mathf.InverseLerp(15, 22, hour) : 0;
        lighting.colorFilter.Override(Color.Lerp(Color.white, MenuCanvas.Rgb(0xB8A8C9), dusk * .55f));
    }

    private void Show(int value)
    {
        float strength = value * .01f;
        vignette.intensity.Override(.4f * strength);
        aberration.intensity.Override(.3f * strength);
        blur.mode.Override(value == 0 ? DepthOfFieldMode.Off : DepthOfFieldMode.Gaussian);
        blur.gaussianMaxRadius.Override(.5f + strength);
        ring.enabled = value > 0;
        Color color = MenuCanvas.Rgb(0xF2C6CE);
        color.a = .65f * strength;
        ring.color = color;
    }

    // Cooking is an overlay canvas. The luminous rim must remain visible above
    // it, while the camera blur stays behind the controls and their labels.
    private RawImage CreateRing()
    {
        var canvas = new GameObject("Luz de frustración", typeof(Canvas)).GetComponent<Canvas>();
        canvas.transform.SetParent(transform, false);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 3001;
        var image = new GameObject("Halo", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        image.raycastTarget = false;
        var rect = image.rectTransform;
        rect.SetParent(canvas.transform, false);
        rect.anchorMin = rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = rect.anchoredPosition = Vector2.zero;
        const int size = 128;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = (x + .5f) / size * 2 - 1, v = (y + .5f) / size * 2 - 1;
            float r = Mathf.Pow(Mathf.Pow(u, 6) + Mathf.Pow(v, 6), 1f / 6);
            float a = Mathf.Clamp01(1 - Mathf.Abs(r - .972f) * 12);
            pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        image.texture = texture;
        return image;
    }

    private void OnDisable()
    {
        if (clock) clock.HourChanged -= Daylight;
        if (stats) stats.OnFrustrationChanged -= Show;
        if (ring) ring.enabled = false;
        if (cameraData) cameraData.renderPostProcessing = wasEnabled;
    }

    private void OnDestroy()
    {
        if (ring) Destroy(ring.texture);
        if (profile) Destroy(profile);
    }
}
