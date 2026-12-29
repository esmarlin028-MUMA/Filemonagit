using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Filomena/Capítulo", fileName = "NuevoCapitulo")]
public sealed class ChapterData : ScriptableObject
{
    [Serializable]
    public struct Modifier
    {
        public string id;
        public float value;
    }

    [SerializeField] private TimeManager.Month month = TimeManager.Month.Abril;
    [SerializeField] private string theme = "";
    [SerializeField] private string judgeName = "";
    [SerializeField] private Modifier[] specialModifiers = Array.Empty<Modifier>();

    public TimeManager.Month Month => month;
    public string Theme => theme;
    public string JudgeName => judgeName;
    public IReadOnlyList<Modifier> SpecialModifiers => specialModifiers;

    public int TargetScore => TargetFor(month);

    public static int TargetFor(TimeManager.Month month) => month switch
    {
        TimeManager.Month.Abril => 30,
        TimeManager.Month.Mayo => 40,
        TimeManager.Month.Junio => 50,
        TimeManager.Month.Julio => 62,
        TimeManager.Month.Agosto => 70,
        TimeManager.Month.Septiembre => 78,
        TimeManager.Month.Octubre => 85,
        TimeManager.Month.Noviembre => 95,
        _ => throw new ArgumentOutOfRangeException(nameof(month))
    };
}
