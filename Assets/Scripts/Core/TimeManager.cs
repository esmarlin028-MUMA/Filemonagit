using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class TimeManager : MonoBehaviour
{
    public enum DayPhase { Mañana, Tarde, Noche }
    public enum Month { Abril = 1, Mayo, Junio, Julio, Agosto, Septiembre, Octubre, Noviembre }

    public const int DaysPerMonth = 4;
    public const int StartHour = 6;
    public const int EndHour = 22;
    internal const double SecondsPerHour = 360.0 / (EndHour - StartHour);

    public event Action<DayPhase> OnPhaseChanged;
    public event Action<int> HourChanged;
    public event Action OnDayEnded;
    // Sólo para un día nuevo. Restaurar una partida también emite HourChanged.
    public event Action DayStarted;

    public Month CurrentMonth { get; private set; } = Month.Abril;
    public int Day { get; private set; } = 1;
    public int Hour { get; private set; } = StartHour;
    public int Minute => (int)(secondsIntoHour * 60 / SecondsPerHour);
    public DayPhase Phase => Hour < 11 ? DayPhase.Mañana :
                             Hour < 16 ? DayPhase.Tarde : DayPhase.Noche;
    public bool CalendarEnded => CurrentMonth == Month.Noviembre &&
                                 Day == DaysPerMonth && Hour == EndHour;
    public bool IsStopped { get; private set; }

    private double secondsIntoHour;
    internal double SecondsIntoHour => secondsIntoHour;

    // Cargar no debe avanzar cultivos ni volver a cerrar el día anterior.
    internal void Restore(Month month, int day, int hour, double elapsed)
    {
        CurrentMonth = month;
        Day = day;
        secondsIntoHour = elapsed;
        IsStopped = false;
        SetHour(hour);
    }

    private void Update()
    {
        if (!CharacterMenu.BlocksGameplay) Advance(Time.deltaTime);
    }

    public void StopClock()
    {
        IsStopped = true;
    }

    internal void Advance(double seconds)
    {
        while (!IsStopped && seconds > 0)
        {
            double remaining = SecondsPerHour - secondsIntoHour;
            if (seconds < remaining)
            {
                secondsIntoHour += seconds;
                return;
            }

            seconds -= remaining;
            secondsIntoHour = 0;
            SetHour(Hour + 1);
            if (Hour != EndHour)
                continue;

            // Listeners see the closing date at 22:00 and can stop the calendar.
            OnDayEnded?.Invoke();
            if (IsStopped || CalendarEnded)
            {
                StopClock();
                return;
            }

            if (Day == DaysPerMonth)
            {
                CurrentMonth++;
                Day = 1;
            }
            else
            {
                Day++;
            }

            SetHour(StartHour);
            DayStarted?.Invoke();
        }
    }

    private void SetHour(int hour)
    {
        DayPhase previous = Phase;
        Hour = hour;
        HourChanged?.Invoke(hour);
        if (Phase != previous)
            OnPhaseChanged?.Invoke(Phase);
    }
}
