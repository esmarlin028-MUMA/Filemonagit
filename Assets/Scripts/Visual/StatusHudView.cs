using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class StatusHudView : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private Text chapter;
    [SerializeField] private Text day;
    [SerializeField] private Text debt;
    [SerializeField] private Text suspicion;

    private TimeManager clock;
    private PlayerStats stats;
    private bool started;

    // Wait for GameManager.Awake to populate its references.
    private void Start()
    {
        started = true;
        Bind();
    }

    private void OnEnable()
    {
        if (started)
            Bind();
    }

    private void Bind()
    {
        if (game == null)
            game = FindFirstObjectByType<GameManager>();
        if (game == null || game.Clock == null || game.Stats == null)
        {
            Debug.LogWarning("Asigna un GameManager activo al HUD de estado.", this);
            return;
        }

        clock = game.Clock;
        stats = game.Stats;
        clock.HourChanged += OnHourChanged;
        game.DebtChanged += ShowDebt;
        stats.SuspicionChanged += ShowSuspicion;
        ShowCalendar();
        ShowDebt(game.Debt);
        ShowSuspicion(stats.Suspicion);
    }

    private void OnDisable()
    {
        if (clock != null) clock.HourChanged -= OnHourChanged;
        if (game != null) game.DebtChanged -= ShowDebt;
        if (stats != null) stats.SuspicionChanged -= ShowSuspicion;
    }

    private void OnHourChanged(int hour)
    {
        // OnDayEnded still reports the closing date. At 06:00 the new date is available.
        if (hour == TimeManager.StartHour)
            ShowCalendar();
    }

    private void ShowCalendar()
    {
        if (chapter != null) chapter.text = $"Capítulo {game.CurrentChapter} · {clock.CurrentMonth}";
        if (day != null) day.text = $"Día {clock.Day} / {TimeManager.DaysPerMonth}";
    }

    private void ShowDebt(int value)
    {
        if (debt != null) debt.text = $"Deuda: {value}";
    }

    private void ShowSuspicion(int value)
    {
        if (suspicion != null) suspicion.text = $"Sospecha: {value}%";
    }
}
