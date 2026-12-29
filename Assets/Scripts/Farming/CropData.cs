using UnityEngine;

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
    [SerializeField] private string cropName;
    [SerializeField] private CropGroup group;
    [SerializeField, Min(1)] private int growthDays = 1;
    [SerializeField, Min(0)] private int seedCost;
    [SerializeField, Min(0)] private int baseValue;

    public string CropName => cropName;
    public CropGroup Group => group;
    public int GrowthDays => Mathf.Max(1, growthDays);
    public int SeedCost => Mathf.Max(0, seedCost);
    public int BaseValue => Mathf.Clamp(baseValue, 0, int.MaxValue / 3);
    public int ShopPrice => BaseValue * 3;
}
