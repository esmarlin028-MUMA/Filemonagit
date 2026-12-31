using System;
using System.Collections.Generic;
using UnityEngine;

// Las dos huertas comparten las mismas reglas. La casilla de cada planta es
// estable aunque se cambie la especie o el orden de los objetos de la escena.
public sealed class GardenPlots
{
    public const int Empty = -1, Growing = -2;
    public const int MinGrowthMinutes = 45;
    private static readonly int[] Durations = { 90, 60, 150, 120, MinGrowthMinutes };
    public static int GrowthMinutes(int item) => Durations[item];

    [Serializable]
    public struct PlotData
    {
        public Vector2Int cell;
        public int crop, remaining;
    }

    [Serializable]
    public sealed class SaveData
    {
        public PlotData[] changes;
    }

    private sealed class Bed
    {
        public SpriteRenderer plant;
        public Vector3 origin, scale;
        public Vector2 center;
        public int original, crop, remaining;
        public string prompt;
        public bool Sprouted => remaining <= GrowthMinutes(crop) / 2;
    }

    private readonly Dictionary<Vector2Int, Bed> beds = new();
    private readonly Sprite[] mature = new Sprite[Durations.Length];
    private VisualCatalog catalog;
    private int lastMinute = -1;
    public int Count => beds.Count;

    internal void Register(Transform child, SpriteRenderer plant, int item)
    {
        mature[item] = plant.sprite;
        beds.Add(Vector2Int.FloorToInt(child.localPosition), new Bed
        {
            plant = plant, original = item, crop = item,
            center = plant.bounds.center, origin = child.localPosition, scale = child.localScale
        });
    }

    // Se cuentan solo los minutos del reloj jugable, incluso al pasar de mes.
    internal void Refresh(TimeManager clock)
    {
        int day = ((int)clock.CurrentMonth - 1) * TimeManager.DaysPerMonth + clock.Day - 1;
        int hour = day * (TimeManager.EndHour - TimeManager.StartHour) + clock.Hour - TimeManager.StartHour;
        int minute = hour * 60 + clock.Minute;
        if (lastMinute == minute) return;
        int elapsed = lastMinute < 0 ? 0 : minute - lastMinute;
        lastMinute = minute;
        if (elapsed <= 0) return;

        foreach (var bed in beds.Values)
        {
            if (bed.remaining == 0) continue;
            bool sprouted = bed.Sprouted;
            bed.remaining = Mathf.Max(0, bed.remaining - elapsed);
            bed.prompt = null;
            if (bed.remaining == 0 || sprouted != bed.Sprouted) Show(bed);
        }
    }

    internal bool TryNearest(Vector2 position, float reach, out Vector2Int cell, out int item)
    {
        float nearest = reach * reach;
        cell = default;
        item = Empty;
        bool found = false;
        foreach (var pair in beds)
        {
            var bed = pair.Value;
            float distance = (bed.center - position).sqrMagnitude;
            if (distance >= nearest || !bed.plant) continue;
            nearest = distance;
            cell = pair.Key;
            item = bed.remaining > 0 ? Growing : bed.crop;
            found = true;
        }
        return found;
    }

    internal string Status(Vector2Int cell, PlayerInventory bag)
    {
        var bed = beds[cell];
        if (bed.crop == Empty) return "Enter · Elegir semilla";
        return bed.prompt ??= $"{bag.ItemName(bed.crop)} · Cosecha en {Duration(bed.remaining)}";
    }

    internal static string Duration(int minutes) => minutes < 60 ? $"{minutes} min" :
        minutes % 60 == 0 ? $"{minutes / 60} h" : $"{minutes / 60} h {minutes % 60} min";

    internal void Harvest(Vector2Int cell) => Set(beds[cell], Empty, 0);

    internal bool TryPlant(Vector2Int cell, int item)
    {
        if (!beds.TryGetValue(cell, out var bed) || bed.crop != Empty ||
            item < 0 || item >= Durations.Length || !mature[item]) return false;
        Set(bed, item, GrowthMinutes(item));
        return true;
    }

    private void Set(Bed bed, int item, int remaining)
    {
        bed.crop = item;
        bed.remaining = remaining;
        bed.prompt = null;
        Show(bed);
    }

    private void Show(Bed bed)
    {
        var plant = bed.plant;
        plant.enabled = bed.crop != Empty;
        if (!plant.enabled) return;
        if (bed.remaining == 0)
        {
            plant.sprite = mature[bed.crop];
            plant.transform.localScale = bed.scale;
            plant.transform.localPosition = bed.origin;
            return;
        }

        // Las semillas y brotes tienen el pivote centrado. Las plantas del mapa
        // lo tienen en la raíz. Mantenemos el centro de interacción de la parcela.
        if (!catalog) catalog = VisualCatalog.LoadDefault();
        var sprite = catalog ? catalog.GrowthIcon(bed.crop, bed.Sprouted) : null;
        if (!sprite) sprite = PlotSprites.Get(bed.Sprouted ? VisualCatalog.Stage.Brote :
            VisualCatalog.Stage.Semilla, false, CropQuality.Normal);
        plant.sprite = sprite;
        plant.transform.localScale = Vector3.one;
        plant.transform.localPosition = bed.origin + Vector3.up * .32f - sprite.bounds.center;
    }

    internal SaveData Capture()
    {
        var changes = new List<PlotData>();
        foreach (var pair in beds)
        {
            var bed = pair.Value;
            if (bed.crop == bed.original && bed.remaining == 0) continue;
            changes.Add(new PlotData { cell = pair.Key, crop = bed.crop, remaining = bed.remaining });
        }
        return new SaveData { changes = changes.ToArray() };
    }

    // JsonUtility puede crear un objeto vacío al leer un campo ausente.
    // Las partidas antiguas identifican sus parcelas solo por "harvested".
    private static bool UsesOldCells(SaveData data, Vector2Int[] harvested) =>
        data?.changes == null || (data.changes.Length == 0 && harvested?.Length > 0);

    internal bool CanRestore(SaveData data, Vector2Int[] harvested)
    {
        var seen = new HashSet<Vector2Int>();
        if (UsesOldCells(data, harvested))
        {
            if (harvested == null || harvested.Length > Count) return false;
            foreach (var cell in harvested)
                if (!beds.ContainsKey(cell) || !seen.Add(cell)) return false;
            return true;
        }
        if (harvested?.Length > 0 || data.changes.Length > Count) return false;
        foreach (var change in data.changes)
        {
            int crop = change.crop;
            if (!beds.ContainsKey(change.cell) || !seen.Add(change.cell) ||
                crop < Empty || crop >= Durations.Length ||
                change.remaining < 0 || (crop == Empty ? change.remaining != 0 :
                    !mature[crop] || change.remaining > GrowthMinutes(crop))) return false;
        }
        return true;
    }

    internal void Restore(SaveData data, Vector2Int[] harvested)
    {
        lastMinute = -1;
        foreach (var bed in beds.Values) Set(bed, bed.original, 0);
        if (UsesOldCells(data, harvested))
        {
            // Las partidas anteriores solo registraban las casillas cosechadas.
            foreach (var cell in harvested) Harvest(cell);
            return;
        }
        foreach (var change in data.changes)
            Set(beds[change.cell], change.crop, change.remaining);
    }
}
