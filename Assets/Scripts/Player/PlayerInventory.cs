using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed partial class PlayerInventory : MonoBehaviour
{
    [Serializable]
    public sealed class SaveData
    {
        public int[] quantities;
        public int[] silver, gold;
        public int milk; // Cero en las partidas anteriores a Berta.
        public int openGates; // Compatibilidad con las dos puertas fijas antiguas.
        public int[] seeds;
        public int apples, wood;
        public Vector2Int[] felled;
        public GardenFences.PieceData[] pieces;
        public bool[] equipped;
        public Vector2Int[] harvested; // Partidas anteriores a la siembra manual.
        public GardenPlots.SaveData garden;
        public HouseKitchen.SaveData kitchen;
    }

    private const int MilkEnergy = 10, MilkPrice = 6;
    private const int Gloves = 0;
    private const int Basket = 1;
    private const int Shovel = 2, Axe = 3, Pliers = 4;
    private static readonly (string name, string effect)[] Gear =
    {
        ("Guantes de huerta", "Cada cosecha cuesta 1 de energía en vez de 2."),
        ("Cesta de mimbre", "Alcanza cultivos hasta media casilla más lejos."),
        ("Pala", "F · Labra la hierba libre que tienes delante."),
        ("Hacha", "F · Tala un árbol adulto para ganar 200 de madera."),
        ("Alicates", "P · Extrae dos semillas de una fruta.")
    };

    private readonly int[] quantities = new int[CropData.ItemCount];
    // La calidad pertenece al total disponible (mochila + gabinetes). Mover
    // un ingrediente entre ambos no lo duplica ni le cambia la calidad.
    private readonly int[] silver = new int[CropData.ItemCount], gold = new int[CropData.ItemCount];
    private readonly bool[] equipped = new bool[Gear.Length];
    private readonly Sprite[] icons = new Sprite[CropData.ItemCount];
    private readonly GardenPlots plots = new();
    private readonly List<Collider2D> ponds = new();
    private GameManager game;
    private CountrysideMap map;
    internal CountrysideMap Map => map;
    private PlayerController2D player;
    private CrowFlock flock;
    private InputAction dig, buildFence, buildGate, demolish, extract;
    private SeedExtractionView extraction;
    private readonly RaycastHit2D[] chopHits = new RaycastHit2D[1];
    private HouseKitchenView kitchenView;
    private JeepShopView shop;
    private SeedMenu seedMenu;
    private MilkingView milking;
    private HouseKitchenArt kitchenArt;
    private BoxCollider2D feet;
    private Transform door;
    private Collider2D jeep;
    private float messageUntil;

    public HouseKitchen Kitchen { get; private set; }
    internal Sprite JeepIcon { get; private set; }
    internal HouseKitchenArt KitchenArt => kitchenArt ??= new HouseKitchenArt();
    internal Sprite MilkIcon { get; private set; }
    public string Prompt { get; private set; } = "";
    // La leche va después de los platos, sin alterar los índices de cultivos ni recetas.
    internal int MilkIndex => CropData.ItemCount + Kitchen.RecipeCount;
    public int MilkCount { get; private set; }
    internal int AppleIndex => MilkIndex + 1;
    internal Sprite AppleIcon { get; private set; }
    public int Wood { get; private set; }
    public int Apples { get; private set; }
    internal bool PliersEquipped => equipped[Pliers];
    internal int Anxiety => game.Stats.Anxiety;
    public int ItemCount => plots.Count > 0 ? AppleIndex + 1 : 0;
    public int EquipmentCount => plots.Count > 0 ? Gear.Length : 0;

    // Las vistas conservan los índices de los artículos, nunca el número de la fila filtrada.
    internal void CollectStock(List<int> result, bool seeds = false)
    {
        result.Clear();
        if (ItemCount == 0) return;
        int length = seeds ? SeedKinds : ItemCount;
        for (int id = 0; id < length; id++)
            if ((seeds ? SeedCount(id) : Quantity(id)) > 0)
                result.Add(id);
    }

    public int Quantity(int index) => index < CropData.ItemCount ? quantities[index] :
        index == AppleIndex ? Apples : index == MilkIndex ? MilkCount : Kitchen.DishCount(index - CropData.ItemCount);
    public string ItemName(int index) => index < CropData.ItemCount ? CropData.NameFor(index) :
        index == AppleIndex ? "Manzana" : index == MilkIndex ? "Leche" : Kitchen.RecipeName(index - CropData.ItemCount);
    public Sprite ItemIcon(int index) => index < CropData.ItemCount ? icons[index] :
        index == AppleIndex ? AppleIcon : index == MilkIndex ? MilkIcon : KitchenArt.Dish(index - CropData.ItemCount);
    public int Price(int index) => index < CropData.ItemCount ? CropData.PriceFor(index) :
        index == AppleIndex ? 8 : index == MilkIndex ? MilkPrice : Kitchen.Price(index - CropData.ItemCount);

    private bool IsDish(int index) => index >= CropData.ItemCount && index < MilkIndex;
    private int Energy(int index) => index < CropData.ItemCount ? CropData.EnergyFor(index) :
        index == AppleIndex ? 10 : index == MilkIndex ? MilkEnergy : Kitchen.Energy(index - CropData.ItemCount);

    public string ItemDescription(int index)
    {
        string benefit = $"+{Energy(index)} energía";
        if (IsDish(index)) benefit += $"   ·   -{Kitchen.Relief(index - CropData.ItemCount)} ansiedad";
        if (index < CropData.ItemCount)
        {
            if (silver[index] > 0) benefit += $" · Plata ×{silver[index]}";
            if (gold[index] > 0) benefit += $" · Oro ×{gold[index]}";
        }
        return $"{benefit}   ·   El jeep paga {Price(index)} monedas.";
    }
    public string EquipmentName(int index) => Gear[index].name;
    public string EquipmentDescription(int index) => Gear[index].effect;
    public bool IsEquipped(int index) => equipped[index];

    public void Initialize(GameManager manager)
    {
        if (game != null) return;
        game = manager;
        Kitchen = new HouseKitchen(quantities, game, silver, gold);
        map = FindFirstObjectByType<CountrysideMap>();
        game.HasWell = map;
        if (!map) return;

        feet = GetComponent<BoxCollider2D>();
        player = GetComponent<PlayerController2D>();
        dig = InputSystem.actions["Player/Dig"];
        buildFence = InputSystem.actions["Player/BuildFence"];
        buildGate = InputSystem.actions["Player/BuildGate"];
        demolish = InputSystem.actions["Player/Demolish"];
        extract = InputSystem.actions["Player/Extract"];
        plots.Bind(map.Garden, feet);
        var catalog = VisualCatalog.LoadDefault();
        if (catalog)
        {
            MilkIcon = catalog.MilkIcon;
            AppleIcon = catalog.AppleIcon;
            for (int i = 0; i < icons.Length; i++)
                icons[i] = catalog.ProduceIcon(i);
        }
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
                for (int i = 0; i < CropData.LegacyItemCount; i++)
                {
                    if (CropData.NameFor(i) != label) continue;
                    if (!icons[i]) icons[i] = plant.sprite;
                    plots.Register(child, plant, i);
                    break;
                }
            }
        }
        flock = map.gameObject.AddComponent<CrowFlock>();
        flock.Initialize(plots, feet, game, map);
    }

    private void OnDestroy() => kitchenArt?.Dispose();

    internal void AddMilk()
    {
        if (MilkCount < int.MaxValue) MilkCount++;
    }

    public string ToggleEquipment(int index)
    {
        bool enable = !equipped[index];
        // Las herramientas se usan de una en una. Guantes y cesta siguen siendo accesorios.
        if (enable && index >= Shovel) Array.Clear(equipped, Shovel, Gear.Length - Shovel);
        equipped[index] = enable;
        return equipped[index] ? "Equipado" : "Retirado";
    }

    public string UseItem(int index)
    {
        if (IsDish(index)) return Kitchen.UseDish(index - CropData.ItemCount);
        if (Quantity(index) == 0) return index == MilkIndex ?
            "Ordeña a Berta para conseguir leche." : "Recoge este cultivo en la huerta.";
        int gain = Mathf.Min(100 - game.Stats.Energy, Energy(index));
        if (gain == 0) return "Ya tienes toda tu energía.";
        if (index == AppleIndex) Apples--;
        else if (index == MilkIndex) MilkCount--;
        else ConsumeProduce(index, 1);
        game.Stats.ModifyEnergy(gain);
        return $"Energía +{gain}";
    }

    private void Update()
    {
        if (!feet || !game) return;
        bool blocked = CharacterMenu.BlocksGameplay || game.HasEnded || player.IsVaulting;
        if (blocked || !equipped[Shovel] || map.InsideHouse) map.Garden.HidePreview();
        if (blocked) return;
        plots.Refresh(game.Clock);
        // Los paneles del jeep y de Berta ya han capturado las teclas si están abiertos.
        var keys = Keyboard.current;
        if (keys != null)
        {
            int tool = keys.digit1Key.wasPressedThisFrame ? Shovel : keys.digit2Key.wasPressedThisFrame ?
                Axe : keys.digit3Key.wasPressedThisFrame ? Pliers : -1;
            if (tool >= 0 && !equipped[tool])
            {
                ToggleEquipment(tool);
                if (tool != Shovel) map.Garden.HidePreview();
                Report(EquipmentDescription(tool));
            }
        }
        bool interact = CharacterMenu.InteractPressed;
        Vector2 position = feet.bounds.center;
        if (extract.WasPressedThisFrame())
        {
            if (!PliersEquipped) Report("Equipa los alicates en X · Equipamiento.");
            else
            {
                if (!extraction) extraction = gameObject.AddComponent<SeedExtractionView>();
                if (!extraction.Open()) Report("Necesitas fruta y espacio para dos semillas.");
            }
            return;
        }
        if (!map.InsideHouse && HandleWorks(position)) return;
        if (!map.InsideHouse && equipped[Shovel])
        {
            Vector2Int target = Vector2Int.FloorToInt(position) + player.FacingStep;
            bool pressed = dig.WasPressedThisFrame();
            bool valid = map.Garden.Preview(target, flock, pressed);
            if (pressed)
            {
                if (valid)
                {
                    plots.Dig(target);
                    Report("Parcela lista · Enter para elegir semilla.");
                }
                else Report("Busca hierba libre para cavar.");
                return;
            }
        }
        if (!interact && Time.time < messageUntil) return;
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
        var gate = map.Fences.GatePrompt(position, interact, player.FacingStep);
        if (gate != null)
        {
            messageUntil = 0;
            Prompt = gate;
            return;
        }
        if (map.Cow && map.Cow.InReach(position))
        {
            Prompt = "Enter · Ordeñar a Berta";
            if (interact)
            {
                messageUntil = 0;
                if (!milking) milking = gameObject.AddComponent<MilkingView>();
                milking.Open(map.Cow);
            }
            return;
        }
        float reach = equipped[Basket] ? 1.65f : 1.15f;
        if (plots.TryNearest(position, reach, out var cell, out int item, player.FacingStep))
        {
            if (item == AppleSeed) item = AppleIndex;
            else if (item > AppleSeed) item = ProduceFromSeed(item);
            if (interact && item >= 0) Harvest(cell, item);
            else if (interact && item == GardenPlots.Empty)
            {
                messageUntil = 0;
                if (!seedMenu) seedMenu = gameObject.AddComponent<SeedMenu>();
                seedMenu.Open(cell);
            }
            else if (interact && item == GardenPlots.Growing)
            {
                bool forbidden = keys?.shiftKey.isPressed == true;
                if (plots.TryCompost(cell, forbidden, game))
                    Report(forbidden ? "Compost prohibido · Oro · Lixiviados" : "Compost aplicado · Plata");
                else if (forbidden && game.ForbiddenStock == 0)
                    Report("No tienes ingredientes prohibidos.");
                else Report(plots.Status(cell, this));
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
        else Prompt = equipped[Shovel] ? "F · Labrar hierba" : equipped[Axe] ? "F · Talar árbol" :
            PliersEquipped ? "P · Extraer semillas" : Wood > 0 ? "B · Cerca   G · Portón   J · Retirar" : "";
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
        if (item == AppleIndex ? Apples == int.MaxValue : Kitchen.Available(item) >= MaxHarvest)
        {
            Report("No hay espacio para más cultivos.");
            return;
        }
        int cost = equipped[Gloves] ? 1 : 2;
        if (game.Stats.Energy < cost)
        {
            Report("Sin energía. Come algo o descansa.");
            return;
        }
        var quality = plots.Harvest(cell);
        if (item == AppleIndex) Apples++;
        else
        {
            quantities[item]++;
            if (quality == CropQuality.Oro) gold[item]++;
            else if (quality == CropQuality.Plata) silver[item]++;
        }
        game.Stats.ModifyEnergy(-cost);
        int anxiety = game.Stats.Anxiety < 100 ? 1 : 0;
        game.Stats.ModifyAnxiety(anxiety);
        Report($"{ItemName(item)} +1 · {quality} · Energía -{cost} · Ansiedad +{anxiety}");
    }

    private void ConsumeProduce(int item, int amount)
    {
        // Se reserva lo mejor para cocinar. Sólo se descuentan unidades de
        // calidad si no quedan suficientes unidades normales.
        quantities[item] -= amount;
        int left = Kitchen.Available(item);
        gold[item] = Math.Min(gold[item], left);
        silver[item] = Math.Min(silver[item], left - gold[item]);
    }

    internal bool TryTakeTomato()
    {
        if (!game || game.HasEnded || game.Clock.IsStopped || quantities[0] <= 0) return false;
        ConsumeProduce(0, 1);
        return true;
    }

    // El jeep compra todos los alimentos. Solo ofrece cultivos y leche.
    internal int BuyPrice(int item) =>
        item < 0 || item >= ItemCount ? 0 : item < CropData.ItemCount ? CropData.ShopPriceFor(item) :
        item == MilkIndex ? 2 * MilkPrice : 0;

    // Los botones y la transacción consultan las mismas reglas. El saldo y las
    // existencias se vuelven a comprobar al confirmar, antes de cambiar la mochila.
    internal string TradeError(int item, int amount, bool buying)
    {
        if (item < 0 || item >= ItemCount || (amount != 1 && amount != 10) ||
            game.HasEnded || game.Clock.IsStopped) return "No se puede comerciar ahora.";
        if (buying)
        {
            int unit = BuyPrice(item);
            if (unit <= 0) return "El jeep no ofrece este alimento.";
            if (unit > game.Money / amount) return "No tienes suficientes monedas.";
            if (item == MilkIndex ? MilkCount > int.MaxValue - amount :
                Kitchen.Available(item) > MaxHarvest - amount)
                return $"No hay espacio para más {ItemName(item)}.";
            return null;
        }
        if (Quantity(item) < amount) return $"Necesitas {amount} de {ItemName(item)} en la mochila.";
        if (Price(item) > (int.MaxValue - game.Money) / amount) return "No caben más monedas.";
        return null;
    }

    internal string Buy(int item, int amount)
    {
        string error = TradeError(item, amount, true);
        if (error != null) return error;
        int cost = BuyPrice(item) * amount;
        if (item == MilkIndex) MilkCount += amount;
        else quantities[item] += amount;
        game.Stats.ModifyMoney(-cost);
        return $"Compraste {ItemName(item)} × {amount}   ·   -{cost} monedas";
    }

    internal string Sell(int item, int amount)
    {
        string error = TradeError(item, amount, false);
        if (error != null) return error;
        int price = Price(item) * amount;
        if (item < CropData.ItemCount) ConsumeProduce(item, amount);
        else if (item == AppleIndex) Apples -= amount;
        else if (item == MilkIndex) MilkCount -= amount;
        else if (!Kitchen.TryRemoveDish(item - CropData.ItemCount, amount)) return "No quedan suficientes platos.";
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
            silver = (int[])silver.Clone(), gold = (int[])gold.Clone(),
            milk = MilkCount,
            wood = Wood, apples = Apples, seeds = (int[])seedCounts.Clone(),
            pieces = map ? map.Fences.Capture() : null,
            felled = map ? map.Garden.Forest.Capture() : null,
            equipped = (bool[])equipped.Clone(),
            garden = plots.Capture(),
            kitchen = Kitchen.Capture()
        };
    }

    private const int TotalMinutes = (TimeManager.EndHour - TimeManager.StartHour) * 60 *
        TimeManager.DaysPerMonth * (int)TimeManager.Month.Noviembre;
    private const int PerPlot = 1 + TotalMinutes / GardenPlots.MinGrowthMinutes;
    private int MaxHarvest => plots.Count * PerPlot;

    public bool CanRestore(SaveData data)
    {
        if ((data?.quantities?.Length != quantities.Length && data?.quantities?.Length != CropData.LegacyItemCount) ||
            (data.equipped?.Length != equipped.Length && data.equipped?.Length != 2 && data.equipped?.Length != 3) ||
            data.milk < 0 || data.openGates < 0 || data.openGates > 3 ||
            !ValidateOrchard(data, out var cleared) ||
            !plots.CanRestore(data.garden, data.harvested, out int savedCount, cleared))
            return false;
        if (!HouseKitchen.CanRestore(data.kitchen, data.quantities, savedCount * PerPlot)) return false;
        if (!(data.silver?.Length > 0) && !(data.gold?.Length > 0)) return true;
        if (data.silver?.Length != quantities.Length || data.gold?.Length != quantities.Length ||
            data.quantities.Length != quantities.Length) return false;
        var stored = data.kitchen?.stored;
        for (int i = 0; i < quantities.Length; i++)
        {
            long available = data.quantities[i] + (stored?.Length > i ? stored[i] : 0);
            if (data.silver[i] < 0 || data.gold[i] < 0 ||
                (long)data.silver[i] + data.gold[i] > available) return false;
        }
        return true;
    }

    public void Restore(SaveData data)
    {
        if (flock) flock.ResetEvent();
        if (map)
        {
            map.Garden.Forest.Restore(data.felled);
            map.Fences.Restore(data.pieces);
        }
        Wood = data.wood;
        Apples = data.apples;
        Array.Clear(seedCounts, 0, seedCounts.Length);
        if (data.seeds?.Length > 0) data.seeds.CopyTo(seedCounts, 0);
        else InitialSeeds().CopyTo(seedCounts, 0);
        plots.Restore(data.garden, data.harvested);
        plots.Refresh(game.Clock);
        Array.Clear(quantities, 0, quantities.Length);
        Array.Clear(silver, 0, silver.Length);
        Array.Clear(gold, 0, gold.Length);
        data.quantities.CopyTo(quantities, 0);
        data.silver?.CopyTo(silver, 0);
        data.gold?.CopyTo(gold, 0);
        MilkCount = data.milk;
        Kitchen.Restore(data.kitchen);
        Array.Clear(equipped, 0, equipped.Length);
        data.equipped.CopyTo(equipped, 0);
        messageUntil = 0;
        Prompt = "";
    }
}
