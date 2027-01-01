using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Kind = MenuIcons.Kind;

// A small pool keeps navigation allocation-free for Canvas objects after the first visit.
internal sealed class MenuCanvas : IDisposable
{
    private readonly RectTransform root, page;
    private RectTransform viewport, content;
    private Rect visibleArea;
    private bool inList;
    private readonly MenuIcons icons = new();
    private readonly List<Image> images = new();
    private readonly List<Text> labels = new();
    private readonly List<(Rect bounds, Action click, bool inList)> controls = new();
    private readonly Sprite paper, tab, portrait, landscape;
    private int imageCount, labelCount;

    public static readonly Color Ink = Rgb(0x503549), Berry = Rgb(0x973E5D),
        Sage = Rgb(0x315F53), Blush = Rgb(0xFFCDD1), Mint = Rgb(0xD4EBD8),
        Cream = Rgb(0xFFF6DC), Lilac = Rgb(0xEAE0F4);

    public static Color Rgb(int value) => new Color32((byte)(value >> 16),
        (byte)(value >> 8), (byte)value, 255);

    public MenuCanvas(Transform owner)
    {
        var canvas = new GameObject("Menú de Filomena", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        root = (RectTransform)canvas.transform;
        root.SetParent(owner, false);
        var overlay = canvas.GetComponent<Canvas>();
        overlay.renderMode = RenderMode.ScreenSpaceOverlay;
        overlay.sortingOrder = 3000;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 660);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        page = (RectTransform)new GameObject("Diario", typeof(RectTransform)).transform;
        page.SetParent(root, false);
        page.sizeDelta = new Vector2(1000, 584);
        paper = Frame(true);
        tab = Frame(false);
        landscape = Meadow();
        var sheet = Resources.Load<Texture2D>("Filomena_Walk");
        if (sheet)
            portrait = Sprite.Create(sheet, new Rect(0, 960, 320, 320), Vector2.one * .5f,
                100, 0, SpriteMeshType.FullRect);
    }

    public void Begin(bool open)
    {
        labelCount = imageCount = 0;
        controls.Clear();
        if (viewport) viewport.gameObject.SetActive(false);
        if (!open) return;
        var shade = Box(0, 0, 0, 0, new Color32(38, 24, 51, 158));
        shade.raycastTarget = true;
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        // Extend to the edges of the display, including very tall and ultrawide views.
        shade.rectTransform.SetParent(root, false);
        shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;
        shade.rectTransform.SetAsFirstSibling();
    }

    public void End()
    {
        for (int i = imageCount; i < images.Count; i++) images[i].gameObject.SetActive(false);
        for (int i = labelCount; i < labels.Count; i++) labels[i].gameObject.SetActive(false);
    }

    public void AlignTopCorner(int margin, int width, bool right = false)
    {
        page.anchorMin = page.anchorMax = page.pivot = right ? Vector2.one : Vector2.up;
        page.sizeDelta = new Vector2(width, page.sizeDelta.y);
        page.anchoredPosition = new Vector2(right ? -margin : margin, -margin);
    }

    // Los elementos y sus zonas de clic se dibujan en coordenadas de la lista.
    // Desplazarla sólo mueve un RectTransform, sin reconstruir las filas.
    public void BeginList(Rect area)
    {
        if (!viewport)
        {
            viewport = (RectTransform)new GameObject("Ventana", typeof(RectTransform), typeof(RectMask2D)).transform;
            viewport.SetParent(page, false);
            viewport.anchorMin = viewport.anchorMax = viewport.pivot = Vector2.up;
            content = (RectTransform)new GameObject("Filas", typeof(RectTransform)).transform;
            content.SetParent(viewport, false);
            content.anchorMin = content.anchorMax = content.pivot = Vector2.up;
        }
        visibleArea = area;
        viewport.gameObject.SetActive(true);
        viewport.SetAsLastSibling();
        viewport.anchoredPosition = new Vector2(area.x, -area.y);
        viewport.sizeDelta = area.size;
        inList = true;
    }

    public void EndList(int height)
    {
        content.sizeDelta = new Vector2(visibleArea.width, height);
        inList = false;
    }

    public void ScrollTo(float y) => content.anchoredPosition = new Vector2(0, y);

    public Vector2 PagePoint(Vector2 screenPosition)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(page, screenPosition, null, out var local);
        return new Vector2(local.x - page.rect.xMin, page.rect.yMax - local.y);
    }

    public void Click(Vector2 screenPosition)
    {
        var point = PagePoint(screenPosition);
        for (int i = controls.Count - 1; i >= 0; i--)
        {
            var control = controls[i];
            var target = point;
            if (control.inList)
            {
                if (!visibleArea.Contains(point)) continue;
                target -= visibleArea.position;
                target.y += content.anchoredPosition.y;
            }
            if (!control.bounds.Contains(target)) continue;
            control.click();
            return;
        }
    }

    public void Button(float x, float y, float w, float h, Action click) =>
        controls.Add((new Rect(x, y, w, h), click, inList));

    private T Place<T>(List<T> pool, ref int index, float x, float y, float w, float h)
        where T : Graphic
    {
        if (index == pool.Count)
        {
            var obj = new GameObject(typeof(T).Name, typeof(RectTransform));
            pool.Add(obj.AddComponent<T>());
        }
        var graphic = pool[index++];
        graphic.gameObject.SetActive(true);
        graphic.raycastTarget = false;
        var rect = graphic.rectTransform;
        var parent = inList ? content : page;
        if (rect.parent != parent) rect.SetParent(parent, false);
        rect.SetAsLastSibling();
        rect.localScale = Vector3.one;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(w, h);
        return graphic;
    }

    public Image Box(float x, float y, float w, float h, Color color, Sprite sprite = null)
    {
        var image = Place(images, ref imageCount, x, y, w, h);
        // Una imagen reutilizada de un icono puede volver a ser un fondo.
        image.preserveAspect = false;
        image.sprite = sprite;
        image.type = sprite && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        image.color = color;
        return image;
    }

    public void Card(int x, int y, int w, int h) => Box(x, y, w, h, Color.white, paper);
    public Image Tint(int x, int y, int w, int h, Color color) => Box(x, y, w, h, color, tab);
    public Image Icon(Kind kind, int x, int y, int size) =>
        Box(x, y, size, size, Color.white, icons.Get(kind));

    public Text Label(string value, int x, int y, int width, int height, int size,
        Color color, TextAnchor align = TextAnchor.MiddleLeft, bool bold = false)
    {
        var t = Place(labels, ref labelCount, x, y, width, height);
        t.font = GameFont.Main;
        t.fontSize = size;
        t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        t.color = color;
        t.alignment = align;
        t.supportRichText = false;
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = Math.Min(15, size);
        t.resizeTextMaxSize = size;
        t.text = value;
        return t;
    }

    public void Bouquet(int x, int y)
    {
        Icon(Kind.Leaves, x, y + 10, 40);
        Icon(Kind.Leaves, x + 30, y + 4, 34);
        Icon(Kind.Flower, x + 15, y, 38);
        Icon(Kind.Flower, x + 44, y + 20, 22);
    }

    public void Banner(TimeManager clock)
    {
        Box(310, 16, 674, 132, Color.white, landscape);
        if (portrait) Box(305, 9, 148, 148, Color.white, portrait);
        Bouquet(305, 104);
        Bouquet(916, 95);
        Label("Filomena", 455, 26, 338, 52, 40, Ink, TextAnchor.MiddleLeft, true);
        Tint(453, 83, 306, 40, Cream);
        Label($"{clock.Day} de {clock.CurrentMonth}    ·    {clock.Hour:00}:{clock.Minute:00}",
            453, 83, 306, 40, 21, Ink, TextAnchor.MiddleCenter, true);
    }

    // Stepped corners, a plum outline and an inset gold line. Only the middle stretches.
    private static Sprite Frame(bool full)
    {
        int n = full ? 15 : 7;
        int cut = full ? 5 : 2;
        var pixels = new Color32[n*n];
        for (int i = 0; i < pixels.Length; i++)
        {
            int x = Math.Min(i % n, n - 1 - i % n);
            int y = Math.Min(i / n, n - 1 - i / n);
            if (x + y < cut) continue;
            int d = Math.Min(Math.Min(x,y), (x + y - cut) / 2);
            Color c = full ? d switch {
                0 => Ink, 1 => Rgb(0xD89284), 2 => Rgb(0xFFE7B5),
                3 => Rgb(0xEFC696), _ => Rgb(0xFFF8E8)
            } : d == 0 ? Rgb(0xE2DBDF) : Color.white;
            pixels[i] = c;
        }
        return Art(n, n, pixels, Vector4.one * (n / 2));
    }

    // Original pixel landscape for the portrait, drawn once at a low resolution.
    private static Sprite Meadow()
    {
        const int w = 225, h = 44;
        var pixels = new Color32[w*h];
        for (int x = 0; x < w; x++)
        for (int y = 0; y < h; y++)
        {
            var color = Color.Lerp(Rgb(0xFFEDCA), Rgb(0xF6C6D4), (y / 5) / 8f);
            if ((x - 183)*(x - 183) + (y - 28)*(y - 28) < 100) color = Rgb(0xFFF9CF);
            int cloud = (x % 80) - 60;
            int band = y - 29 + x / 80 * 4;
            if (band >= 0 && band < 3 && Math.Abs(cloud) < 15 ||
                band >= 0 && cloud*cloud + band*band < 56) color = Rgb(0xFFF4E6);
            if (y < 12 + 5 * Mathf.Cos(.07f*x)) color = Rgb(0xB2CCAE);
            if (y < 8 + 5 * Mathf.Sin(.08f*x)) color = Rgb(0x78AD88);
            if (y < 6 && (x*19 + y*7) % 37 < 2) color = Cream;
            pixels[y*w+x] = color;
        }
        return Art(w, h, pixels, Vector4.zero);
    }

    private static Sprite Art(int w, int h, Color32[] pixels, Vector4 border)
    {
        var tex = new Texture2D(w,h,TextureFormat.RGBA32,false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0,0,w,h), Vector2.one * .5f, 33.333f, 0,
            SpriteMeshType.FullRect, border);
    }

    public void Dispose()
    {
        icons.Dispose();
        foreach (var art in new[] {paper, tab, landscape})
        {
            Object.Destroy(art.texture);
            Object.Destroy(art);
        }
        if (portrait) Object.Destroy(portrait);
        if (root) Object.Destroy(root.gameObject);
    }
}
