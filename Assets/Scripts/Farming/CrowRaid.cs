using System;

// Toda la bandada comparte un sorteo y un reloj, incluso si huye antes de tiempo.
public sealed class CrowRaid
{
    public enum Phase { Waiting, Descending, Stealing, Fleeing }
    public const double Descent = 1.75, Theft = 5, Flight = 2;
    private const double Interval = 10;
    private readonly Random random;
    private double sinceCheck;

    public Phase State { get; private set; }
    public double Elapsed { get; private set; }

    public CrowRaid(Random random) => this.random = random;

    public void Reset()
    {
        sinceCheck = 0;
        Clear();
    }

    internal void Clear() => Change(Phase.Waiting);

    private void Change(Phase phase)
    {
        State = phase;
        Elapsed = 0;
    }

    // Sólo devuelve true en el instante del robo. Acercarse en el último
    // fotograma también protege el cultivo.
    public bool Step(double seconds, bool startled)
    {
        sinceCheck += seconds;
        if (sinceCheck >= Interval)
        {
            sinceCheck -= Interval;
            if (random.Next(10) == 0 && State == Phase.Waiting)
            {
                Change(Phase.Descending);
                return false;
            }
        }

        if (State == Phase.Waiting) return false;
        Elapsed += seconds;
        if (State == Phase.Fleeing)
        {
            if (Elapsed >= Flight) Clear();
        }
        else if (startled) Change(Phase.Fleeing);
        else if (State == Phase.Descending && Elapsed >= Descent) Change(Phase.Stealing);
        else if (State == Phase.Stealing && Elapsed >= Theft)
        {
            Change(Phase.Fleeing);
            return true;
        }
        return false;
    }
}
