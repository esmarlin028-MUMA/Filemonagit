using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerInventory : MonoBehaviour
{
    [Serializable]
    public sealed class SaveData
    {
        public int[] quantities;
        public bool[] equipped;
        public Vector2Int[] harvested;
    }

    // Item order is shared with saved games. Crop names match the map's planted sprites.
    private static readonly (string name, int energy, int price)[] Produce =
    {
        ("Tomate", 8, 5), ("Zanahoria", 10, 6), ("Berenjena", 12, 7),
        ("Repollo", 14, 8), ("Fresa", 6, 9)
    };

    private const int Gloves = 0;
    private const int Basket = 1;
    private static readonly (string name, string effect)[] Gear =
    {
        ("Guantes de huerta", "Cada cosecha cuesta 1 de energía en vez de 2."),
        ("Cesta de mimbre", "Alcanza cultivos hasta media casilla más lejos.")
    };

    private readonly int[] quantities = new int[Produce.Length];
    private readonly bool[] equipped = new bool[Gear.Length];
    private readonly Sprite[] icons = new Sprite[Produce.Length];
    private readonly Dictionary<Vector2Int, (SpriteRenderer plant, int item, Vector2 center)> crops = new();
    private readonly HashSet<Vector2Int> harvested = new();
    private readonly List<Collider2D> ponds = new();
    private GameManager game;
    private BoxCollider2D feet;
    private Transform door;
    private Collider2D jeep;
    private float messageUntil;

    public string Prompt { get; private set; } = "";
    public int ItemCount => crops.Count > 0 ? Produce.Length : 0;
    public int EquipmentCount => crops.Count > 0 ? Gear.Length : 0;
    public int Quantity(int index) => quantities[index];
    public string ItemName(int index) => Produce[index].name;
    public Sprite ItemIcon(int index) => icons[index];
    public string ItemDescription(int index) =>
        $"+{Produce[index].energy} de energía. El Jeep paga {Produce[index].price} monedas.";
    public string EquipmentName(int index) => Gear[index].name;
    public string EquipmentDescription(int index) => Gear[index].effect;
    public bool IsEquipped(int index) => equipped[index];

    public void Initialize(GameManager manager)
    {
        if (game != null) return;
        game = manager;
        var map = FindFirstObjectByType<CountrysideMap>();
        if (!map) return;

        feet = GetComponent<BoxCollider2D>();
        // Baked and runtime maps have the same child names. Index once, using the cell
        // for persistence so that changing hierarchy order never swaps harvested plants.
        foreach (Transform child in map.transform)
        {
            string label = child.name;
            if (label == "Casa") door = child;
            else if (label == "Jeep" && child.TryGetComponent(out Collider2D vehicle))
                jeep = vehicle;
            else if ((label == "Estanque" || label == "Orilla del norte") &&
                     child.TryGetComponent(out Collider2D shore))
                ponds.Add(shore);
            else if (child.TryGetComponent(out SpriteRenderer plant))
            {
                for (int i = 0; i < Produce.Length; i++)
                {
                    if (Produce[i].name != label) continue;
                    icons[i] = plant.sprite;
                    crops.Add(Vector2Int.FloorToInt(child.localPosition), (plant, i, plant.bounds.center));
                    break;
                }
            }
        }
        game.Clock.OnDayEnded += Regrow;
    }

    private void OnDestroy()
    {
        if (game && game.Clock) game.Clock.OnDayEnded -= Regrow;
    }

    public string ToggleEquipment(int index)
    {
        equipped[index] = !equipped[index];
        return equipped[index] ? "Equipado" : "Retirado";
    }

    public string UseItem(int index)
    {
        if (quantities[index] == 0) return "Recoge este cultivo en la huerta.";
        int gain = Mathf.Min(100 - game.Stats.Energy, Produce[index].energy);
        if (gain == 0) return "Ya tienes toda tu energía.";
        quantities[index]--;
        game.Stats.ModifyEnergy(gain);
        return $"Energía +{gain}";
    }

    private void Update()
    {
        if (!feet || !game || CharacterMenu.BlocksGameplay || game.HasEnded) return;
        bool interact = CharacterMenu.InteractPressed;
        if (!interact && Time.time < messageUntil) return;

        Vector2 position = feet.bounds.center;
        float reach = equipped[Basket] ? 1.65f : 1.15f;
        float nearest = reach * reach;
        Vector2Int cell = default;
        int item = -1;
        foreach (var pair in crops)
        {
            float distance = (pair.Value.center - position).sqrMagnitude;
            if (distance >= nearest || !pair.Value.plant || !pair.Value.plant.enabled) continue;
            nearest = distance;
            cell = pair.Key;
            item = pair.Value.item;
        }

        if (item >= 0)
        {
            if (interact) Harvest(cell, item);
            else Prompt = $"Enter · Cosechar {ItemName(item)}";
        }
        else if (jeep && (jeep.ClosestPoint(position) - position).sqrMagnitude <= 1.44f)
            Trade(interact);
        else if (CanRest(position))
        {
            if (interact) Rest();
            else Prompt = "Enter · Descansar";
        }
        else Prompt = "";
    }

    private void Harvest(Vector2Int cell, int item)
    {
        int cost = equipped[Gloves] ? 1 : 2;
        if (game.Stats.Energy < cost)
        {
            Report("Sin energía. Come algo o descansa.");
            return;
        }
        harvested.Add(cell);
        crops[cell].plant.enabled = false;
        quantities[item]++;
        game.Stats.ModifyEnergy(-cost);
        int anxiety = game.Stats.Anxiety < 100 ? 1 : 0;
        game.Stats.ModifyAnxiety(anxiety);
        Report($"{ItemName(item)} +1 · Energía -{cost} · Ansiedad +{anxiety}");
    }

    private void Trade(bool interact)
    {
        int item = Array.FindIndex(quantities, count => count > 0);
        if (item < 0)
        {
            Prompt = "Trae tu cosecha para venderla.";
            return;
        }
        int price = Produce[item].price;
        if (!interact)
        {
            Prompt = $"Enter · Vender {ItemName(item)} (+{price})";
            return;
        }
        if (game.Money > int.MaxValue - price)
        {
            Report("No caben más monedas.");
            return;
        }
        quantities[item]--;
        game.Stats.ModifyMoney(price);
        Report($"{ItemName(item)} -1 · Monedas +{price}");
    }

    private bool CanRest(Vector2 position)
    {
        if (door && ((Vector2)door.position - position).sqrMagnitude <= 2.25f) return true;
        foreach (var shore in ponds)
            if (shore && (shore.ClosestPoint(position) - position).sqrMagnitude <= 1.44f)
                return true;
        return false;
    }

    private void Rest()
    {
        int energy = Mathf.Min(20, 100 - game.Stats.Energy);
        int relief = Mathf.Min(10, game.Stats.Anxiety);
        game.Stats.ModifyEnergy(energy);
        game.Stats.ModifyAnxiety(-relief);
        Report(energy + relief == 0 ? "Ya has descansado." : $"Energía +{energy} · Ansiedad -{relief}");
    }

    private void Report(string message)
    {
        Prompt = message;
        messageUntil = Time.time + 1.25f;
    }

    private void Regrow()
    {
        foreach (var cell in harvested)
            crops[cell].plant.enabled = true;
        harvested.Clear();
    }

    public SaveData Capture()
    {
        var cells = new Vector2Int[harvested.Count];
        harvested.CopyTo(cells);
        return new SaveData
        {
            quantities = (int[])quantities.Clone(),
            equipped = (bool[])equipped.Clone(),
            harvested = cells
        };
    }

    public bool CanRestore(SaveData data)
    {
        if (data?.quantities?.Length != quantities.Length || data.equipped?.Length != equipped.Length ||
            data.harvested == null || data.harvested.Length > crops.Count)
            return false;
        int maxHarvest = crops.Count * TimeManager.DaysPerMonth * (int)TimeManager.Month.Noviembre;
        foreach (int quantity in data.quantities)
            if (quantity < 0 || quantity > maxHarvest) return false;
        var seen = new HashSet<Vector2Int>();
        foreach (var cell in data.harvested)
            if (!crops.ContainsKey(cell) || !seen.Add(cell)) return false;
        return true;
    }

    public void Restore(SaveData data)
    {
        Regrow();
        data.quantities.CopyTo(quantities, 0);
        data.equipped.CopyTo(equipped, 0);
        foreach (var cell in data.harvested)
        {
            harvested.Add(cell);
            crops[cell].plant.enabled = false;
        }
        messageUntil = 0;
        Prompt = "";
    }
}
