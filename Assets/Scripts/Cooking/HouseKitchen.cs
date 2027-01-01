using System;
using System.Collections.Generic;

// La despensa y el plato en preparación pertenecen a la partida, no al panel
// de una estación. Cerrar un minijuego no gasta ingredientes de nuevo.
public sealed class HouseKitchen
{
    public enum Phase { Idle, Wash, Cut, Bake, Serve }
    public const int MistakeLimit = 3;
    public int Mistakes { get; private set; }

    [Serializable]
    public sealed class SaveData : CookingSessionManager.BatchSaveData
    {
        public int[] stored;
        public int[] dishes;
        public int[] completedMonths;
        public Phase phase;
        public int mistakes;
        public int recipeId; // 0 = sin plato. El orden de las recetas se conserva al guardar.
    }

    // El índice identifica al plato en las partidas guardadas. Añadir siempre al final.
    private const int OriginalRecipeCount = 4;
    private static readonly (string name, int energy, int relief, int satisfaction, int price,
        string description, int[] items)[] Recipes =
    {
        ("Tomate asado", 18, 5, 45, 11,
            "Tomate jugoso con los bordes dorados al horno.", Items("tomato")),
        ("Tarta de fresa", 16, 8, 55, 16,
            "Una tarta crujiente con fresas recién cortadas.", Items("Fresa")),
        ("Berenjena rellena", 34, 10, 75, 24,
            "Berenjena tierna con un relleno de tomate asado.", Items("eggplant", "tomato")),
        ("Rollitos de huerta", 38, 12, 90, 28,
            "Hojas de repollo que envuelven tiras de zanahoria.", Items("Repollo", "carrot")),
        ("Moro de guandules", 36, 9, 68, 30,
            "Arroz suelto con guandules tiernos y cilantro fresco.", Items("rice", "pigeon_pea", "cilantro")),
        ("Chenchén con habichuelas", 38, 10, 70, 32,
            "Maíz partido con habichuelas cremosas y pimiento asado.", Items("corn", "beans", "pepper")),
        ("Pastelón de plátano", 44, 12, 82, 42,
            "Capas de plátano dorado con habichuelas, cebolla y ajo.", Items("plantain", "beans", "onion", "garlic")),
        ("Yuca al mojo", 30, 8, 60, 29,
            "Yuca suave bañada en mojo de ajo y limón.", Items("cassava", "garlic", "lemon")),
        ("Crema de calabaza", 32, 11, 64, 30,
            "Calabaza y papa trituradas con cebolla dorada.", Items("pumpkin", "potato", "onion")),
        ("Lentejas guisadas", 38, 9, 72, 33,
            "Lentejas a fuego lento con trocitos de zanahoria y tomate.", Items("lentil", "carrot", "tomato")),
        ("Remolacha asada", 30, 14, 76, 39,
            "Remolacha tibia sobre lechuga y pepino con un toque de limón.", Items("beet", "lettuce", "cucumber", "lemon")),
        ("Aguacate relleno", 40, 13, 78, 43,
            "Aguacate cremoso con arroz, tomate y hojas de cilantro.", Items("avocado", "rice", "tomato", "cilantro")),
        ("Batata en almíbar", 24, 9, 56, 20,
            "Rodajas de batata glaseadas con miel de caña.", Items("sweet_potato", "sugarcane")),
        ("Bizcocho de café", 33, 8, 69, 32,
            "Bizcocho de maíz con café tostado y caramelo de caña.", Items("coffee", "sugarcane", "corn")),
        ("Dulce de moras", 22, 14, 63, 29,
            "Moras en almíbar de caña con hojas de menta.", Items("blackberry", "mint", "sugarcane")),
        ("Pan de maíz y limón", 30, 10, 66, 31,
            "Pan de maíz dorado con ralladura de limón y azúcar de caña.", Items("corn", "lemon", "sugarcane"))
    };

    // Una unidad por ingrediente. Solo repollo y fresa carecen de ID oficial.
    private static int[] Items(params string[] crops)
    {
        var items = new int[crops.Length];
        for (int i = 0; i < crops.Length; i++)
        {
            int item = 0;
            while (item < CropData.ItemCount && (CropData.IdFor(item) ?? CropData.NameFor(item)) != crops[i])
                item++;
            if (item == CropData.ItemCount || Array.IndexOf(items, item, 0, i) >= 0)
                throw new InvalidOperationException($"Ingrediente desconocido o duplicado en el recetario: {crops[i]}.");
            items[i] = item;
        }
        return items;
    }

    private static readonly int[] GroupCounts = Array.ConvertAll(Recipes, recipe =>
    {
        var groups = new HashSet<CropGroup>();
        foreach (int item in recipe.items) groups.Add(CropData.GroupFor(item));
        return groups.Count;
    });

    private readonly GameManager game;
    private readonly int[] bag, stored, silver, gold;
    private readonly int[] dishes = new int[Recipes.Length];
    private readonly int[] completedMonths = new int[Recipes.Length];
    private readonly CookingSessionManager.Batch batch = new();

    internal HouseKitchen(int[] quantities, GameManager manager, int[] silver = null, int[] gold = null)
    {
        bag = quantities;
        this.silver = silver;
        this.gold = gold;
        stored = new int[bag.Length];
        game = manager;
    }

    public Phase CurrentPhase { get; private set; }
    public int ActiveRecipe { get; private set; } = -1;
    public int IngredientCount => bag.Length;
    public static int TotalRecipes => Recipes.Length;
    public int RecipeCount => TotalRecipes;
    public string RecipeName(int recipe) => Recipes[recipe].name;
    public string Description(int recipe) => Recipes[recipe].description;
    public int Price(int recipe) => Recipes[recipe].price;
    public int Satisfaction(int recipe) => Recipes[recipe].satisfaction;
    public int DishCount(int recipe) => dishes[recipe];
    public int Energy(int recipe) => Recipes[recipe].energy;
    public int Relief(int recipe) => Recipes[recipe].relief;
    public IReadOnlyList<int> Ingredients(int recipe) => Recipes[recipe].items;
    public int Required(int recipe, int item) => Array.IndexOf(Recipes[recipe].items, item) >= 0 ? 1 : 0;
    public int Stored(int item) => stored[item];
    public int Available(int item) => bag[item] + stored[item];
    public float LastScore { get; private set; }
    public CropQuality LastQuality { get; private set; }
    public bool LastRepeated { get; private set; }
    public int RepeatPenalty => ChapterData.RepeatPercent(game.Clock.CurrentMonth);
    public bool Repeats(int recipe) =>
        SatisfactionCalculator.IsRepeat(completedMonths[recipe], game.Clock.CurrentMonth);

    // La mochila y el gabinete comparten calidades. Se usa la mejor unidad de
    // cada ingrediente y se puntúa con la calidad más baja de esas unidades.
    private CropQuality BestQuality(int item) =>
        gold?[item] > 0 ? CropQuality.Oro : silver?[item] > 0 ? CropQuality.Plata : CropQuality.Normal;

    public CropQuality PreviewQuality(int recipe)
    {
        if (recipe == ActiveRecipe) return batch.Quality;
        var quality = CropQuality.Oro;
        foreach (int item in Recipes[recipe].items)
        {
            var best = BestQuality(item);
            if (best < quality) quality = best;
        }
        return quality;
    }

    public float PreviewScore(int recipe) =>
        SatisfactionCalculator.Calculate(Satisfaction(recipe), PreviewQuality(recipe), GroupCounts[recipe],
            recipe == ActiveRecipe && Seasoned, Repeats(recipe), game.Clock.CurrentMonth);
    internal int Frustration => game.Stats.Frustration;
    internal int ForbiddenStock => game.ForbiddenStock;
    internal int BreathsUsed => batch.BreathsUsed;
    internal float Precision => batch.Precision;
    internal bool Seasoned => batch.Seasoned;
    internal bool Paused => batch.Paused;
    internal bool Stopped => game.HasEnded || game.Clock.IsStopped;
    private bool CanAct => CurrentPhase != Phase.Idle && !Stopped && !Paused;

    internal bool TryBreathe() => CanAct && batch.TryBreathe(game.Stats);
    internal bool TrySipWine(bool blood) => CanAct && batch.TrySipWine(game.Stats, blood);
    internal bool TrySacrifice() => CanAct && game.TrySacrifice();
    internal bool TrySeason() => CanAct && batch.TrySeason(game);

    public bool TryStore(int item) => Transfer(item, bag, stored);
    public bool TryTake(int item) => Transfer(item, stored, bag);

    private static bool Transfer(int item, int[] from, int[] to)
    {
        if (item < 0 || item >= from.Length || from[item] <= 0) return false;
        from[item]--;
        to[item]++;
        return true;
    }

    public bool HasIngredients(int recipe)
    {
        if (recipe < 0 || recipe >= RecipeCount) return false;
        foreach (int item in Recipes[recipe].items)
            if (item >= bag.Length || Available(item) < 1) return false;
        return true;
    }

    public bool CanStart(int recipe) =>
        CurrentPhase == Phase.Idle && !game.HasEnded && !game.Clock.IsStopped && HasIngredients(recipe);

    public bool TryStart(int recipe)
    {
        if (!CanStart(recipe)) return false;
        // Primero la mochila, después las reservas de los gabinetes.
        var quality = PreviewQuality(recipe);
        foreach (int item in Recipes[recipe].items)
        {
            if (bag[item] > 0) bag[item]--;
            else stored[item]--;
            if (gold?[item] > 0) gold[item]--;
            else if (silver?[item] > 0) silver[item]--;
        }
        batch.Begin(quality);
        ActiveRecipe = recipe;
        CurrentPhase = Phase.Wash;
        return true;
    }

    public bool FinishWashing() => Advance(Phase.Wash, Phase.Cut);
    public bool FinishCutting() => Advance(Phase.Cut, Phase.Bake);
    public bool FinishBaking() => Advance(Phase.Bake, Phase.Serve);

    // Ingredients were already taken at the start. A ruined dish cannot be served.
    public bool RegisterMistake()
    {
        if (!CanAct) return false;
        if (CurrentPhase == Phase.Cut) batch.Miss(game.Stats);
        return ++Mistakes >= MistakeLimit && TryDiscardBatch();
    }

    public bool TryDiscardBatch()
    {
        if (!CanAct) return false;
        batch.Begin(CropQuality.Normal);
        CurrentPhase = Phase.Idle;
        ActiveRecipe = -1;
        Mistakes = 0;
        return true;
    }

    private bool Advance(Phase expected, Phase next)
    {
        if (CurrentPhase != expected || !CanAct) return false;
        CurrentPhase = next;
        return true;
    }

    public string FinishServing()
    {
        if (!Advance(Phase.Serve, Phase.Idle)) return "";
        int recipe = ActiveRecipe;
        var month = game.Clock.CurrentMonth;
        LastQuality = batch.Quality;
        LastRepeated = Repeats(recipe);
        LastScore = PreviewScore(recipe);
        completedMonths[recipe] |= 1 << ((int)month - 1);
        dishes[recipe]++;
        ActiveRecipe = -1;
        Mistakes = 0;
        batch.Submit(game, LastScore);
        return $"{RecipeName(recipe)} +1 en la mochila.\n{LastScore:0.#} pts" +
            (LastRepeated ? $" · Repetición −{RepeatPenalty}%" : "");
    }

    public bool TryRemoveDish(int recipe, int amount)
    {
        if (recipe < 0 || recipe >= RecipeCount || amount <= 0 || dishes[recipe] < amount) return false;
        dishes[recipe] -= amount;
        return true;
    }

    public string UseDish(int recipe)
    {
        if (dishes[recipe] == 0) return "Prepara este plato en la casita.";
        var dish = Recipes[recipe];
        var stats = game.Stats;
        int gain = Math.Min(100 - stats.Energy, dish.energy);
        int relief = Math.Min(stats.Anxiety, dish.relief);
        if (gain + relief == 0) return "Ya tienes toda la energía y estás en calma.";
        dishes[recipe]--;
        stats.ModifyEnergy(gain);
        stats.ModifyAnxiety(-relief);
        return gain == 0 ? $"Ansiedad -{relief}" :
            relief == 0 ? $"Energía +{gain}" : $"Energía +{gain} · Ansiedad -{relief}";
    }

    internal SaveData Capture()
    {
        var data = new SaveData
        {
            stored = (int[])stored.Clone(), dishes = (int[])dishes.Clone(),
            completedMonths = (int[])completedMonths.Clone(),
            phase = CurrentPhase, mistakes = Mistakes, recipeId = ActiveRecipe + 1
        };
        batch.Capture(data);
        return data;
    }

    internal static bool CanRestore(SaveData data, int[] quantities, int maxHarvest)
    {
        // Las partidas anteriores a la casa no tienen datos de cocina.
        int[] stock = data?.stored;
        bool empty = stock == null || stock.Length == 0;
        if (!empty && stock.Length != quantities.Length && stock.Length != CropData.LegacyItemCount) return false;
        for (int i = 0; i < quantities.Length; i++)
        {
            int amount = empty || i >= stock.Length ? 0 : stock[i];
            if (amount < 0 || quantities[i] < 0 || quantities[i] > maxHarvest - amount)
                return false;
        }
        if (data == null) return true;
        if (!data.ValidBatch(data.phase != Phase.Idle)) return false;
        // Las partidas de cuatro recetas se amplían con ceros en Restore.
        int dishSlots = data.dishes?.Length ?? 0;
        int historySlots = data.completedMonths?.Length ?? 0;
        if (dishSlots != 0 && historySlots != 0 && dishSlots != historySlots) return false;
        int slots = Math.Max(dishSlots, historySlots);
        if (slots == 0) slots = OriginalRecipeCount;
        if (slots != OriginalRecipeCount && slots != TotalRecipes) return false;
        if (historySlots > 0)
        {
            foreach (int months in data.completedMonths)
                if (months < 0 || months >= 1 << (int)TimeManager.Month.Noviembre) return false;
        }
        // En partidas anteriores se comía el plato al emplatarlo.
        if (dishSlots > 0)
        {
            foreach (int count in data.dishes)
                if (count < 0 || count > maxHarvest) return false;
        }
        if (data.phase == Phase.Idle) return data.recipeId == 0 && data.mistakes == 0;
        if (data.mistakes < 0 || data.mistakes >= MistakeLimit) return false;
        return !empty && maxHarvest > 0 && Enum.IsDefined(typeof(Phase), data.phase) &&
               data.recipeId > 0 && data.recipeId <= slots;
    }

    internal void Restore(SaveData data)
    {
        LastScore = 0;
        LastRepeated = false;
        LastQuality = CropQuality.Normal;
        Array.Clear(stored, 0, stored.Length);
        data?.stored?.CopyTo(stored, 0);
        Array.Clear(dishes, 0, dishes.Length);
        data?.dishes?.CopyTo(dishes, 0);
        Array.Clear(completedMonths, 0, completedMonths.Length);
        data?.completedMonths?.CopyTo(completedMonths, 0);
        batch.Restore(data);
        CurrentPhase = data?.phase ?? Phase.Idle;
        Mistakes = data?.mistakes ?? 0;
        ActiveRecipe = (data?.recipeId ?? 0) - 1;
    }
}
