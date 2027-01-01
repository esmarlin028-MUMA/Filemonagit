using System;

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

    // Cantidades en el orden de PlayerInventory: tomate, zanahoria, berenjena, repollo, fresa.
    private static readonly (string name, int energy, int relief, int satisfaction, int price,
        string description, int[] amounts)[] Recipes =
    {
        ("Tomate asado", 18, 5, 45, 11,
            "Tomate jugoso con los bordes dorados al horno.", new[] { 1, 0, 0, 0, 0 }),
        ("Tarta de fresa", 16, 8, 55, 16,
            "Una tarta crujiente con fresas recién cortadas.", new[] { 0, 0, 0, 0, 1 }),
        ("Berenjena rellena", 34, 10, 75, 24,
            "Berenjena tierna con un relleno de tomate asado.", new[] { 1, 0, 1, 0, 0 }),
        ("Rollitos de huerta", 38, 12, 90, 28,
            "Hojas de repollo que envuelven tiras de zanahoria.", new[] { 0, 1, 0, 1, 0 })
    };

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
    public int RecipeCount => Recipes.Length;
    public string RecipeName(int recipe) => Recipes[recipe].name;
    public string Description(int recipe) => Recipes[recipe].description;
    public int Price(int recipe) => Recipes[recipe].price;
    public int Satisfaction(int recipe) => Recipes[recipe].satisfaction;
    public int DishCount(int recipe) => dishes[recipe];
    public int Energy(int recipe) => Recipes[recipe].energy;
    public int Relief(int recipe) => Recipes[recipe].relief;
    public int Required(int recipe, int item) =>
        item < Recipes[recipe].amounts.Length ? Recipes[recipe].amounts[item] : 0;
    public int Stored(int item) => stored[item];
    public int Available(int item) => bag[item] + stored[item];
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
        for (int i = 0; i < bag.Length; i++)
            if (Available(i) < Required(recipe, i)) return false;
        return true;
    }

    public bool CanStart(int recipe) =>
        CurrentPhase == Phase.Idle && !game.HasEnded && !game.Clock.IsStopped && HasIngredients(recipe);

    public bool TryStart(int recipe)
    {
        if (!CanStart(recipe)) return false;
        // Primero la mochila, después las reservas de los gabinetes.
        CropQuality quality = CropQuality.Oro;
        for (int i = 0; i < Recipes[recipe].amounts.Length; i++)
        {
            int amount = Required(recipe, i);
            if (amount == 0) continue;
            int carried = Math.Min(bag[i], amount);
            bag[i] -= carried;
            stored[i] -= amount - carried;
            // La mochila y los gabinetes comparten las cuentas de calidad.
            int best = Math.Min(gold?[i] ?? 0, amount);
            int second = Math.Min(silver?[i] ?? 0, amount - best);
            if (best > 0) gold[i] -= best;
            if (second > 0) silver[i] -= second;
            if (best + second < amount) quality = CropQuality.Normal;
            else if (second > 0 && quality == CropQuality.Oro) quality = CropQuality.Plata;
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
        var used = new System.Collections.Generic.HashSet<CropGroup>();
        for (int i = 0; i < Recipes[recipe].amounts.Length; i++)
            if (Required(recipe, i) > 0) used.Add(CropData.GroupFor(i));
        bool repeat = SatisfactionCalculator.IsRepeat(completedMonths[recipe], month);
        float score = SatisfactionCalculator.Calculate(Satisfaction(recipe), batch.Quality, used.Count,
            Seasoned, repeat, month);
        completedMonths[recipe] |= 1 << ((int)month - 1);
        dishes[recipe]++;
        ActiveRecipe = -1;
        Mistakes = 0;
        batch.Submit(game, score);
        return $"{RecipeName(recipe)} +1 en la mochila.\n{score:0.#} pts" +
            (repeat ? $" · Repetición −{ChapterData.RepeatPercent(month)}%" : "");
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
        if (!empty && stock.Length != quantities.Length && stock.Length != 5) return false;
        for (int i = 0; i < quantities.Length; i++)
        {
            int amount = empty || i >= stock.Length ? 0 : stock[i];
            if (amount < 0 || quantities[i] < 0 || quantities[i] > maxHarvest - amount)
                return false;
        }
        if (data == null) return true;
        if (!data.ValidBatch(data.phase != Phase.Idle)) return false;
        if (data.completedMonths != null && data.completedMonths.Length != 0)
        {
            if (data.completedMonths.Length != Recipes.Length) return false;
            foreach (int months in data.completedMonths)
                if (months < 0 || months >= 1 << (int)TimeManager.Month.Noviembre) return false;
        }
        // En partidas anteriores se comía el plato al emplatarlo.
        if (data.dishes != null && data.dishes.Length != 0)
        {
            if (data.dishes.Length != Recipes.Length) return false;
            foreach (int count in data.dishes)
                if (count < 0 || count > maxHarvest) return false;
        }
        if (data.phase == Phase.Idle) return data.recipeId == 0 && data.mistakes == 0;
        if (data.mistakes < 0 || data.mistakes >= MistakeLimit) return false;
        return !empty && maxHarvest > 0 && Enum.IsDefined(typeof(Phase), data.phase) &&
               data.recipeId > 0 && data.recipeId <= Recipes.Length;
    }

    internal void Restore(SaveData data)
    {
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
