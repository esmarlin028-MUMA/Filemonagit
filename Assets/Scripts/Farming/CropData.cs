using UnityEngine;
using static CropGroup;

public enum CropGroup
{
    [InspectorName("Granos/Legumbres")] GranosLegumbres,
    [InspectorName("Raíces/Víveres")] RaicesViveres,
    [InspectorName("Hortalizas/Bulbos")] HortalizasBulbos,
    [InspectorName("Frutas/Cítricos")] FrutasCitricos,
    [InspectorName("Hierbas/Especias")] HierbasEspecias
}

[CreateAssetMenu(menuName = "Filomena/Cultivo", fileName = "NuevoCultivo")]
public sealed class CropData : ScriptableObject
{
    // El orden de la mochila forma parte del guardado. Repollo y fresa son
    // ingredientes de recetas antiguas, no IDs adicionales del catálogo GDD.
    public const int LegacyItemCount = 5;
    public const int ItemCount = 28;
    public const int SeedPrice = 5;
    private static readonly (string id, string name, CropGroup group, int minutes, int energy, int price)[]
        Produce = new (string, string, CropGroup, int, int, int)[ItemCount]
    {
        ("tomato", "Tomate", HortalizasBulbos, 2 * TreePlot.DayMinutes, 8, 5),
        ("carrot", "Zanahoria", RaicesViveres, TreePlot.DayMinutes, 10, 6),
        ("eggplant", "Berenjena", HortalizasBulbos, 3 * TreePlot.DayMinutes, 12, 7),
        (null, "Repollo", HortalizasBulbos, 120, 14, 8),
        (null, "Fresa", FrutasCitricos, 45, 6, 9),
        Standard("rice", "Arroz", GranosLegumbres),
        Standard("corn", "Maíz", GranosLegumbres),
        Standard("beans", "Habichuelas", GranosLegumbres),
        Standard("pigeon_pea", "Guandules", GranosLegumbres),
        Standard("lentil", "Lenteja", GranosLegumbres),
        Standard("coffee", "Café", GranosLegumbres),
        Standard("potato", "Papa", RaicesViveres),
        Standard("cassava", "Yuca", RaicesViveres),
        Standard("sweet_potato", "Batata", RaicesViveres),
        Standard("pumpkin", "Calabaza", HortalizasBulbos),
        Standard("beet", "Remolacha", RaicesViveres),
        Standard("pepper", "Pimiento", HortalizasBulbos),
        Standard("cucumber", "Pepino", HortalizasBulbos),
        Standard("lettuce", "Lechuga", HortalizasBulbos),
        Standard("onion", "Cebolla", HortalizasBulbos),
        Standard("garlic", "Ajo", HortalizasBulbos),
        Standard("plantain", "Plátano", RaicesViveres),
        Standard("avocado", "Aguacate", FrutasCitricos),
        Standard("lemon", "Limón", FrutasCitricos),
        Standard("blackberry", "Mora", FrutasCitricos),
        Standard("cilantro", "Cilantro", HierbasEspecias),
        Standard("mint", "Menta", HierbasEspecias),
        Standard("sugarcane", "Caña de azúcar", HierbasEspecias)
    };

    // Sin ficha individual se conserva el día base y el valor del tomate.
    private static (string, string, CropGroup, int, int, int) Standard(string id, string name, CropGroup group) =>
        (id, name, group, TreePlot.DayMinutes, 8, 5);

    public static string IdFor(int item) => Produce[item].id;
    public static string NameFor(int item) => Produce[item].name;
    public static CropGroup GroupFor(int item) => Produce[item].group;
    public static int MinutesFor(int item) => Produce[item].minutes;
    public static int EnergyFor(int item) => Produce[item].energy;
    public static int PriceFor(int item) => Produce[item].price;
    public static int ShopPriceFor(int item) => PriceFor(item) * 3;

    [SerializeField] private string cropName;
    [SerializeField] private CropGroup group;
    [SerializeField, Min(1)] private int growthDays = 1;
    [SerializeField, Min(0)] private int seedCost;
    [SerializeField, Min(0)] private int baseValue;

    public string CropName => cropName;
    // Las fichas de la escena de prueba siguen siendo válidas por su nombre.
    private int Item => System.Array.FindIndex(Produce, row => row.id != null && row.name == cropName);
    public CropGroup Group => Item is var i && i >= 0 ? GroupFor(i) : group;
    public int GrowthDays => Item is var i && i >= 0 ? MinutesFor(i) / TreePlot.DayMinutes : Mathf.Max(1, growthDays);
    public int SeedCost => Item >= 0 ? SeedPrice : Mathf.Max(0, seedCost);
    public int BaseValue => Item is var i && i >= 0 ? PriceFor(i) : Mathf.Clamp(baseValue, 0, int.MaxValue / 3);
    public int ShopPrice => BaseValue * 3;
}
