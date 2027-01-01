using System;
using System.Collections.Generic;
using UnityEngine;

// Las dos huertas comparten las mismas reglas. La casilla de cada planta es
// estable aunque se cambie la especie o el orden de los objetos de la escena.
public sealed class GardenPlots
{
    public const int Empty = -1, Growing = -2;
    private const int Apple = PlayerInventory.AppleSeed;
    public const int MinGrowthMinutes = 45;
    public static int GrowthMinutes(int seed) => seed == Apple ? TreePlot.DayMinutes :
        CropData.MinutesFor(PlayerInventory.ProduceFromSeed(seed));

    [Serializable]
    public struct PlotData
    {
        public Vector2Int cell;
        public int crop, remaining;
        public CropQuality quality;
        public bool dug, regrowing;
        public bool gateOpen; // Solo se lee para admitir archivos anteriores a las cercas manuales.
    }

    [Serializable]
    public sealed class SaveData
    {
        public PlotData[] changes;
    }

    private sealed class Bed
    {
        public SpriteRenderer plant;
        public TreePlot tree;
        public Vector2Int cell;
        public bool regrowing;
        public Vector3 origin, scale;
        public Vector2 center;
        public int original, crop, remaining, version;
        public CropQuality quality;
        public string prompt;
        public bool Sprouted => remaining <= GrowthMinutes(crop) / 2;
    }

    private readonly Dictionary<Vector2Int, Bed> beds = new();
    private readonly Sprite[] mature = new Sprite[PlayerInventory.SeedKinds];
    private VisualCatalog catalog;
    private GardenGround ground;
    private BoxCollider2D feet;
    private readonly RaycastHit2D[] obstruction = new RaycastHit2D[1];
    private int nextVersion;
    private int lastMinute = -1;
    public int Count => beds.Count;
    internal int FixedCount { get; private set; }

    internal void Bind(GardenGround terrain, BoxCollider2D playerFeet)
    {
        ground = terrain;
        feet = playerFeet;
        catalog = VisualCatalog.LoadDefault();
        if (catalog)
            for (int kind = Apple + 1; kind < mature.Length; kind++)
                mature[kind] = catalog.MatureIcon(kind);
    }

    internal void Register(Transform child, SpriteRenderer plant, int item)
    {
        mature[item] = plant.sprite;
        beds.Add(Vector2Int.FloorToInt(child.localPosition), new Bed
        {
            cell = Vector2Int.FloorToInt(child.localPosition), plant = plant, original = item, crop = item, version = ++nextVersion,
            center = plant.bounds.center, origin = child.localPosition, scale = child.localScale
        });
        FixedCount++;
    }

    internal void Dig(Vector2Int cell)
    {
        var plant = ground.Till(cell);
        beds.Add(cell, new Bed
        {
            cell = cell, plant = plant, original = Empty, crop = Empty,
            center = (Vector2)cell + new Vector2(.5f, .5f),
            origin = plant.transform.localPosition, scale = plant.transform.localScale
        });
    }

    internal void CollectCrops(List<Vector2Int> results)
    {
        results.Clear();
        foreach (var entry in beds)
            if (entry.Value.crop != Empty && !entry.Value.regrowing) results.Add(entry.Key);
    }

    // Crecer no cambia la identidad. Cosechar y replantar sí.
    internal int CropVersion(Vector2Int cell) =>
        beds.TryGetValue(cell, out var bed) && bed.crop != Empty ? bed.version : -1;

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
            if (bed.remaining == 0) bed.regrowing = false;
            bed.prompt = null;
            if (bed.remaining == 0 || sprouted != bed.Sprouted) Show(bed);
        }
    }

    internal bool TryNearest(Vector2 position, float reach, out Vector2Int cell, out int item,
        Vector2Int facing)
    {
        float range = reach * reach;
        float nearest = range;
        var target = Vector2Int.FloorToInt(position) + facing;
        cell = default;
        item = Empty;
        bool found = false;
        foreach (var pair in beds)
        {
            var bed = pair.Value;
            float distance = (bed.center - position).sqrMagnitude;
            // Permite atender un árbol desde el bancal contiguo, sin colocar
            // los pies dentro del tronco. Las demás parcelas conservan su alcance.
            bool facingTree = pair.Key == target && bed.tree != null;
            if (distance >= range || (!facingTree && distance >= nearest) || !bed.plant) continue;
            // La cesta amplía el alcance, pero no atraviesa una valla cerrada.
            if (distance > .001f && feet.Raycast((bed.center - position).normalized,
                default(ContactFilter2D), obstruction, Mathf.Sqrt(distance)) != 0 &&
                obstruction[0].collider != bed.tree?.Trunk) continue;
            nearest = distance;
            cell = pair.Key;
            item = bed.remaining > 0 ? Growing : bed.crop;
            found = true;
            if (facingTree) break;
        }
        return found;
    }

    internal string Status(Vector2Int cell, PlayerInventory bag)
    {
        var bed = beds[cell];
        if (bed.crop == Empty) return "Enter · Elegir semilla";
        if (bed.prompt != null) return bed.prompt;
        string action = bed.crop == Apple ? "" : bed.quality == CropQuality.Normal ?
            " · Enter: compost · Mayús+Enter: prohibido" : $" · {bed.quality}";
        return bed.prompt = $"{bag.SeedName(bed.crop)} · {Duration(bed.remaining)}{action}";
    }

    internal static string Duration(int minutes) => minutes >= TreePlot.DayMinutes ?
        $"{minutes / TreePlot.DayMinutes} d" + (minutes % TreePlot.DayMinutes == 0 ? "" :
            $" {Duration(minutes % TreePlot.DayMinutes)}") :
        minutes < 60 ? $"{minutes} min" :
        minutes % 60 == 0 ? $"{minutes / 60} h" : $"{minutes / 60} h {minutes % 60} min";

    internal bool TryCompost(Vector2Int cell, bool forbidden, GameManager game)
    {
        if (!beds.TryGetValue(cell, out var bed) || bed.crop == Apple || bed.remaining <= 0 ||
            bed.quality != CropQuality.Normal || game.HasEnded || game.Clock.IsStopped ||
            forbidden && !game.TryUseForbiddenIngredient()) return false;
        bed.quality = forbidden ? CropQuality.Oro : CropQuality.Plata;
        bed.prompt = null;
        if (forbidden) game.Contaminate(WaterQuality.Leachate);
        return true;
    }

    internal CropQuality Harvest(Vector2Int cell)
    {
        var bed = beds[cell];
        var quality = bed.quality;
        // Cosechar o robar la manzana deja el árbol adulto en su sitio.
        if (bed.crop == Apple && bed.remaining == 0) Set(bed, Apple, TreePlot.DayMinutes, true);
        else Set(bed, Empty, 0);
        return quality;
    }

    internal bool TryChop(Collider2D hit)
    {
        var cell = Vector2Int.FloorToInt(hit.transform.position);
        if (!beds.TryGetValue(cell, out var bed) || bed.tree?.Trunk != hit ||
            (bed.remaining != 0 && !bed.regrowing)) return false;
        Set(bed, Empty, 0);
        return true;
    }

    internal bool TryPlant(Vector2Int cell, int kind, PlayerInventory inventory)
    {
        if (!beds.TryGetValue(cell, out var bed) || bed.crop != Empty ||
            kind < 0 || kind >= mature.Length || inventory.SeedCount(kind) == 0) return false;
        if (kind == Apple ? !TreePlot.HasRoom(cell) : !mature[kind]) return false;
        if (!inventory.ChangeSeeds(kind, -1)) return false;
        Set(bed, kind, GrowthMinutes(kind));
        return true;
    }

    private void Set(Bed bed, int item, int remaining, bool regrowing = false, CropQuality quality = CropQuality.Normal)
    {
        if (bed.tree != null && item != Apple)
        {
            bed.tree.Remove();
            bed.tree = null;
        }
        bed.regrowing = regrowing;
        bed.version = ++nextVersion;
        bed.crop = item;
        bed.quality = quality;
        bed.remaining = remaining;
        bed.prompt = null;
        Show(bed);
    }

    private void Show(Bed bed)
    {
        var plant = bed.plant;
        plant.enabled = bed.crop != Empty && bed.crop != Apple;
        if (bed.crop == Apple)
        {
            if (!catalog) catalog = VisualCatalog.LoadDefault();
            bed.tree ??= new TreePlot(ground.Root, bed.cell);
            bed.tree.Show(catalog, ground.Forest.Leaves, bed.remaining, bed.regrowing);
            return;
        }
        if (!plant.enabled) return;
        if (bed.remaining == 0)
        {
            plant.sprite = mature[bed.crop];
            plant.transform.localScale = bed.scale;
            plant.transform.localPosition = bed.origin;
            if (bed.crop > Apple)
            {
                var bounds = plant.sprite.bounds;
                float scale = .86f / Mathf.Max(bounds.size.x, bounds.size.y);
                plant.transform.localScale = Vector3.one * scale;
                plant.transform.localPosition -= new Vector3(bounds.center.x, bounds.min.y, 0) * scale;
            }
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
            bool dug = bed.original == Empty;
            if (!dug && bed.crop == bed.original && bed.remaining == 0 && bed.quality == CropQuality.Normal) continue;
            changes.Add(new PlotData
            {
                cell = pair.Key, crop = bed.crop, remaining = bed.remaining,
                dug = dug, regrowing = bed.regrowing, quality = bed.quality
            });
        }
        return new SaveData { changes = changes.ToArray() };
    }

    // JsonUtility puede crear un objeto vacío al leer un campo ausente.
    // Las partidas antiguas identifican sus parcelas solo por "harvested".
    private static bool UsesOldCells(SaveData data, Vector2Int[] harvested) =>
        data?.changes == null || (data.changes.Length == 0 && harvested?.Length > 0);

    private bool FixedBed(Vector2Int cell) => beds.TryGetValue(cell, out var bed) && bed.original != Empty;

    internal bool CanRestore(SaveData data, Vector2Int[] harvested, out int savedCount,
        HashSet<Vector2Int> cleared = null)
    {
        savedCount = FixedCount;
        var seen = new HashSet<Vector2Int>();
        if (UsesOldCells(data, harvested))
        {
            if (harvested == null || harvested.Length > FixedCount) return false;
            foreach (var cell in harvested)
                if (!FixedBed(cell) || !seen.Add(cell)) return false;
            return true;
        }
        if (harvested?.Length > 0 || data.changes.Length > CountrysideMap.Width * CountrysideMap.Height) return false;
        foreach (var change in data.changes)
        {
            int crop = change.crop;
            if (change.dug)
            {
                if (ground == null || !ground.IsGrass(change.cell, cleared)) return false;
                savedCount++;
            }
            else if (!FixedBed(change.cell) || change.gateOpen) return false;
            if (!seen.Add(change.cell) ||
                crop < Empty || crop >= mature.Length ||
                (uint)change.quality > (uint)CropQuality.Oro ||
                ((crop == Empty || crop == Apple) && change.quality != CropQuality.Normal) ||
                change.regrowing && (crop != Apple || change.remaining == 0) ||
                change.remaining < 0 || (crop == Empty ? change.remaining != 0 :
                    (crop != Apple && !mature[crop]) || change.remaining > GrowthMinutes(crop))) return false;
        }
        return true;
    }

    internal void Restore(SaveData data, Vector2Int[] harvested)
    {
        lastMinute = -1;
        ground?.ResetBeds();
        var added = new List<Vector2Int>();
        foreach (var pair in beds)
            if (pair.Value.original == Empty) added.Add(pair.Key);
        foreach (var cell in added) beds.Remove(cell);
        foreach (var bed in beds.Values) Set(bed, bed.original, 0);
        if (UsesOldCells(data, harvested))
        {
            // Las partidas anteriores solo registraban las casillas cosechadas.
            foreach (var cell in harvested) Harvest(cell);
            return;
        }
        foreach (var change in data.changes)
        {
            if (change.dug) Dig(change.cell);
            Set(beds[change.cell], change.crop, change.remaining, change.regrowing, change.quality);
        }
    }
}
