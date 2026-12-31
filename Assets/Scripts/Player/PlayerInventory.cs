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
        public Vector2Int[] harvested; // Partidas anteriores a la siembra manual.
        public GardenPlots.SaveData garden;
        public HouseKitchen.SaveData kitchen;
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
    private readonly GardenPlots plots = new();
    private readonly List<Collider2D> ponds = new();
    private GameManager game;
    private CountrysideMap map;
    private HouseKitchenView kitchenView;
    private JeepShopView shop;
    private SeedMenu seedMenu;
    private HouseKitchenArt kitchenArt;
    private BoxCollider2D feet;
    private Transform door;
    private Collider2D jeep;
    private float messageUntil;

    public HouseKitchen Kitchen { get; private set; }
    internal Sprite JeepIcon { get; private set; }
    internal HouseKitchenArt KitchenArt => kitchenArt ??= new HouseKitchenArt();
    public string Prompt { get; private set; } = "";
    // Los platos siguen a los cultivos en la interfaz. Cada grupo conserva sus propios
    // índices en el guardado para que las recetas no cambien el orden de los cultivos.
    public int ItemCount => plots.Count > 0 ? Produce.Length + Kitchen.RecipeCount : 0;
    public int EquipmentCount => plots.Count > 0 ? Gear.Length : 0;
    public int Quantity(int index) => index < Produce.Length ?
        quantities[index] : Kitchen.DishCount(index - Produce.Length);
    public string ItemName(int index) => index < Produce.Length ?
        Produce[index].name : Kitchen.RecipeName(index - Produce.Length);
    public Sprite ItemIcon(int index) => index < Produce.Length ?
        icons[index] : KitchenArt.Dish(index - Produce.Length);
    public int Price(int index) => index < Produce.Length ?
        Produce[index].price : Kitchen.Price(index - Produce.Length);
    public string ItemDescription(int index)
    {
        int dish = index - Produce.Length;
        string benefit = dish < 0 ? $"+{Produce[index].energy} energía" :
            $"+{Kitchen.Energy(dish)} energía   ·   -{Kitchen.Relief(dish)} ansiedad";
        return $"{benefit}   ·   El jeep paga {Price(index)} monedas.";
    }
    public string EquipmentName(int index) => Gear[index].name;
    public string EquipmentDescription(int index) => Gear[index].effect;
    public bool IsEquipped(int index) => equipped[index];

    public void Initialize(GameManager manager)
    {
        if (game != null) return;
        game = manager;
        Kitchen = new HouseKitchen(quantities, game);
        map = FindFirstObjectByType<CountrysideMap>();
        if (!map) return;

        feet = GetComponent<BoxCollider2D>();
        var catalog = VisualCatalog.LoadDefault();
        if (catalog)
            for (int i = 0; i < icons.Length; i++)
                icons[i] = catalog.ProduceIcon(i);
        // Baked and runtime maps have the same child names. Index once, using the cell
        // for persistence so that changing hierarchy order never swaps harvested plants.
        foreach (Transform child in map.transform)
        {
            string label = child.name;
            if (label == "Casa") door = child;
            else if (label == "Jeep" && child.TryGetComponent(out Collider2D vehicle))
            {
                jeep = vehicle;
                JeepIcon = child.GetComponent<SpriteRenderer>().sprite;
            }
            else if ((label == "Estanque" || label == "Estanque del norte" || label == "Orilla del norte") &&
                     child.TryGetComponent(out Collider2D shore))
                ponds.Add(shore);
            else if (child.TryGetComponent(out SpriteRenderer plant))
            {
                for (int i = 0; i < Produce.Length; i++)
                {
                    if (Produce[i].name != label) continue;
                    if (!icons[i]) icons[i] = plant.sprite;
                    plots.Register(child, plant, i);
                    break;
                }
            }
        }
    }

    private void OnDestroy() => kitchenArt?.Dispose();

    public string ToggleEquipment(int index)
    {
        equipped[index] = !equipped[index];
        return equipped[index] ? "Equipado" : "Retirado";
    }

    public string UseItem(int index)
    {
        if (index >= Produce.Length) return Kitchen.UseDish(index - Produce.Length);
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
        plots.Refresh(game.Clock);
        bool interact = CharacterMenu.InteractPressed;
        if (!interact && Time.time < messageUntil) return;

        Vector2 position = feet.bounds.center;
        if (map.InsideHouse)
        {
            Inside(position, interact);
            return;
        }
        if (door && Mathf.Abs(door.position.x - position.x) <= .96f &&
            position.y >= door.position.y - 1.45f && position.y <= door.position.y + .32f)
        {
            Prompt = "Enter · Entrar a la casita";
            if (interact)
            {
                map.WalkThroughDoor(door.position);
                Prompt = "";
                messageUntil = 0;
            }
            return;
        }
        float reach = equipped[Basket] ? 1.65f : 1.15f;
        if (plots.TryNearest(position, reach, out var cell, out int item))
        {
            if (interact && item >= 0) Harvest(cell, item);
            else if (interact && item == GardenPlots.Empty)
            {
                messageUntil = 0;
                if (!seedMenu) seedMenu = gameObject.AddComponent<SeedMenu>();
                seedMenu.Open(plots, cell);
            }
            else Prompt = item >= 0 ? $"Enter · Cosechar {ItemName(item)}" : plots.Status(cell, this);
        }
        else if (jeep && ItemCount > 0 && (jeep.ClosestPoint(position) - position).sqrMagnitude <= 1.44f)
        {
            Prompt = "Enter · Tienda del jeep";
            if (interact)
            {
                if (!shop) shop = gameObject.AddComponent<JeepShopView>();
                shop.Open(game);
            }
        }
        else if (CanRest(position))
        {
            if (interact) Rest();
            else Prompt = "Enter · Descansar";
        }
        else Prompt = "";
    }

    private void Inside(Vector2 position, bool interact)
    {
        var station = HouseRoom.Nearby(position);
        Prompt = station switch
        {
            HouseRoom.Place.Door => "Enter · Salir a la huerta",
            HouseRoom.Place.Bed => "Enter · Descansar",
            HouseRoom.Place.Cabinet => "Enter · Gabinetes · Guardar o retirar",
            HouseRoom.Place.Sink => "Enter · Fregadero · Preparar recetas",
            HouseRoom.Place.Oven => "Enter · Horno",
            _ => Kitchen.CurrentPhase switch
            {
                HouseKitchen.Phase.Wash or HouseKitchen.Phase.Cut => "Continúa la preparación en el fregadero",
                HouseKitchen.Phase.Bake or HouseKitchen.Phase.Serve => "Lleva la preparación al horno",
                _ => ""
            }
        };
        if (!interact) return;
        messageUntil = 0;
        switch (station)
        {
            case HouseRoom.Place.Door:
                map.WalkThroughDoor(door.position);
                Prompt = "";
                break;
            case HouseRoom.Place.Bed:
                Rest();
                break;
            case HouseRoom.Place.Cabinet:
            case HouseRoom.Place.Sink:
            case HouseRoom.Place.Oven:
                if (!kitchenView) kitchenView = gameObject.AddComponent<HouseKitchenView>();
                kitchenView.Open(station);
                break;
        }
    }

    private void Harvest(Vector2Int cell, int item)
    {
        int cost = equipped[Gloves] ? 1 : 2;
        if (game.Stats.Energy < cost)
        {
            Report("Sin energía. Come algo o descansa.");
            return;
        }
        plots.Harvest(cell);
        quantities[item]++;
        game.Stats.ModifyEnergy(-cost);
        int anxiety = game.Stats.Anxiety < 100 ? 1 : 0;
        game.Stats.ModifyAnxiety(anxiety);
        Report($"{ItemName(item)} +1 · Energía -{cost} · Ansiedad +{anxiety}");
    }

    internal string Sell(int item, int amount)
    {
        if (item < 0 || item >= ItemCount || (amount != 1 && amount != 10) ||
            game.HasEnded || game.Clock.IsStopped) return "No se puede vender ahora.";
        if (Quantity(item) < amount) return $"Necesitas {amount} de {ItemName(item)} en la mochila.";
        int price = Price(item) * amount;
        if (game.Money > int.MaxValue - price) return "No caben más monedas.";
        if (item < Produce.Length) quantities[item] -= amount;
        else if (!Kitchen.TryRemoveDish(item - Produce.Length, amount)) return "No quedan suficientes platos.";
        game.Stats.ModifyMoney(price);
        return $"Vendiste {ItemName(item)} × {amount}   ·   +{price} monedas";
    }

    private bool CanRest(Vector2 position)
    {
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

    public SaveData Capture()
    {
        plots.Refresh(game.Clock);
        return new SaveData
        {
            quantities = (int[])quantities.Clone(),
            equipped = (bool[])equipped.Clone(),
            garden = plots.Capture(),
            kitchen = Kitchen.Capture()
        };
    }

    public bool CanRestore(SaveData data)
    {
        if (data?.quantities?.Length != quantities.Length || data.equipped?.Length != equipped.Length ||
            !plots.CanRestore(data.garden, data.harvested))
            return false;
        const int totalMinutes = (TimeManager.EndHour - TimeManager.StartHour) * 60 *
            TimeManager.DaysPerMonth * (int)TimeManager.Month.Noviembre;
        int maxHarvest = plots.Count * (1 + totalMinutes / GardenPlots.MinGrowthMinutes);
        return HouseKitchen.CanRestore(data.kitchen, data.quantities, maxHarvest);
    }

    public void Restore(SaveData data)
    {
        plots.Restore(data.garden, data.harvested);
        plots.Refresh(game.Clock);
        data.quantities.CopyTo(quantities, 0);
        Kitchen.Restore(data.kitchen);
        data.equipped.CopyTo(equipped, 0);
        messageUntil = 0;
        Prompt = "";
    }
}
