using System.Collections.Generic;
using UnityEngine;

public sealed partial class PlayerInventory
{
    // El sexto hueco de semillas siempre es el manzano, fuera de la despensa.
    public const int AppleSeed = 5;
    public const int SeedKinds = CropData.ItemCount + 1;
    public const int SeedPrice = CropData.SeedPrice;
    public const int StartingSeeds = 2;
    private readonly int[] seedCounts = InitialSeeds();
    private VisualCatalog seedCatalog;

    private static int[] InitialSeeds()
    {
        var seeds = new int[SeedKinds];
        System.Array.Fill(seeds, StartingSeeds, 0, AppleSeed + 1);
        return seeds;
    }

    internal static int ProduceFromSeed(int kind) => kind > AppleSeed ? kind - 1 : kind;

    private static bool ValidSeed(int kind) => kind >= 0 && kind < SeedKinds;
    public int SeedCount(int kind) => ValidSeed(kind) ? seedCounts[kind] : 0;
    internal string SeedName(int kind) => !ValidSeed(kind) ? "" :
        kind == AppleSeed ? "Manzano" : CropData.NameFor(ProduceFromSeed(kind));

    internal Sprite SeedIcon(int kind)
    {
        if (!ValidSeed(kind)) return null;
        if (!seedCatalog) seedCatalog = VisualCatalog.LoadDefault();
        var icon = seedCatalog ? seedCatalog.GrowthIcon(kind, false) : null;
        if (icon) return icon;
        return kind == AppleSeed ? AppleIcon : icons[ProduceFromSeed(kind)];
    }

    internal bool ChangeSeeds(int kind, int amount)
    {
        if (!ValidSeed(kind)) return false;
        long next = (long)seedCounts[kind] + amount;
        if (next < 0 || next > int.MaxValue) return false;
        seedCounts[kind] = (int)next;
        return true;
    }

    internal string SeedBuyError(int kind, int quantity)
    {
        if (!ValidSeed(kind) || (quantity != 1 && quantity != 10) ||
            !game || game.HasEnded || game.Clock.IsStopped)
            return "No se pueden comprar semillas ahora.";
        if (game.Money < SeedPrice * quantity) return "No tienes suficientes monedas.";
        if (seedCounts[kind] > int.MaxValue - quantity) return "No caben más semillas.";
        return null;
    }

    internal bool BuySeeds(int kind, int quantity)
    {
        if (SeedBuyError(kind, quantity) != null || !ChangeSeeds(kind, quantity)) return false;
        game.Stats.ModifyMoney(-SeedPrice * quantity);
        return true;
    }

    internal bool TrySow(Vector2Int cell, int kind) =>
        map && !map.InsideHouse && !game.HasEnded && plots.TryPlant(cell, kind, this);

    // Se conserva el orden de alimentos de las partidas antiguas. La manzana
    // está después de la leche, pero su semilla ocupa el sexto hueco.
    private int SeedForFruit(int item) => item == AppleIndex ? AppleSeed : item;

    internal bool CanExtract(int item) =>
        PliersEquipped && !game.HasEnded && !game.Clock.IsStopped &&
        (item == AppleIndex || item is 0 or 2 or 4) && Quantity(item) > 0 &&
        SeedCount(SeedForFruit(item)) <= int.MaxValue - 2;

    internal bool Extract(int item, bool success)
    {
        if (!CanExtract(item)) return false;
        if (success && !ChangeSeeds(SeedForFruit(item), 2)) return false;
        if (item == AppleIndex) Apples--;
        else ConsumeProduce(item, 1);
        return true;
    }

    private bool HandleWorks(Vector2 position)
    {
        var target = Vector2Int.FloorToInt(position) + player.FacingStep;
        if (demolish.WasPressedThisFrame())
        {
            int refund = map.Fences.Refund(target);
            if (refund == 0) Report("Apunta a una cerca o un portón.");
            else if (Wood > int.MaxValue - refund) Report("No cabe más madera.");
            else if (map.Fences.Remove(target))
            {
                Wood += refund;
                Report($"Pieza retirada · Madera +{refund}");
            }
            return true;
        }
        bool gate = buildGate.WasPressedThisFrame();
        if (gate || buildFence.WasPressedThisFrame())
        {
            int cost = gate ? GardenFences.GateCost : GardenFences.FenceCost;
            if (Wood < cost) Report($"Necesitas {cost} de madera.");
            else if (!map.Garden.IsAvailable(target, flock) || !map.Fences.Place(target, gate))
                Report("Construye sobre hierba libre.");
            else
            {
                Wood -= cost;
                Report(gate ? "Portón listo · Enter para abrir" : "Cerca lista · Espacio para saltar");
            }
            return true;
        }
        if (!equipped[Axe] || !dig.WasPressedThisFrame()) return false;
        if (Wood > int.MaxValue - Woodland.Yield) Report("No cabe más madera.");
        else if (feet.Cast(player.FacingStep, default(ContactFilter2D), chopHits, 1.1f) == 0 ||
            !(plots.TryChop(chopHits[0].collider) || map.Garden.Forest.Chop(chopHits[0].collider)))
            Report("Mira hacia un árbol adulto cercano.");
        else
        {
            Wood += Woodland.Yield;
            Report($"Madera +{Woodland.Yield} · Total {Wood}");
        }
        return true;
    }

    private bool ValidateOrchard(SaveData data, out HashSet<Vector2Int> cleared)
    {
        cleared = null;
        if (data.wood < 0 || data.apples < 0) return false;
        if (data.seeds?.Length > 0 && ((data.seeds.Length != SeedKinds && data.seeds.Length != AppleSeed + 1) ||
            System.Array.Exists(data.seeds, count => count < 0))) return false;
        int tools = 0;
        for (int i = Shovel; i < data.equipped.Length; i++)
            if (data.equipped[i] && ++tools > 1) return false;
        if (!map) return !(data.felled?.Length > 0 || data.pieces?.Length > 0);
        if (!map.Garden.Forest.Validate(data.felled, out cleared)) return false;
        if (data.pieces == null || data.pieces.Length == 0) return true;
        if (data.pieces.Length > CountrysideMap.Width * CountrysideMap.Height) return false;
        // Validar el mapa guardado, no las construcciones de la partida actual.
        var occupied = new HashSet<Vector2Int>();
        if (data.garden?.changes != null)
            foreach (var plot in data.garden.changes) occupied.Add(plot.cell);
        foreach (var piece in data.pieces)
            if (piece.open && !piece.gate || !occupied.Add(piece.cell) ||
                !map.Garden.IsGrass(piece.cell, cleared)) return false;
        return true;
    }
}
