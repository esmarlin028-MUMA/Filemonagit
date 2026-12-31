using System;

// El reloj lo aporta la vista. No hay corrutinas ni temporizadores que sigan
// corriendo al cerrar el menú o al cambiar de escena.
public sealed class MilkingSession
{
    public enum Phase { Cooldown, ActiveWindow, Resolved, Ended }
    public enum Result { None, Milked, Early, Wrong, Timeout }

    public const int UdderCount = 3, AttemptLimit = 10, ErrorLimit = 3;
    public const double WindowSeconds = 1.5, FeedbackSeconds = .8;
    private readonly Random random = new();

    public Phase State { get; private set; }
    public Result LastResult { get; private set; }
    public double Deadline { get; private set; }
    public int ActiveUdder { get; private set; } = -1;
    public int Attempts { get; private set; }
    public int Errors { get; private set; }
    public int Milk => Attempts - Errors;
    public bool Failed => Errors >= ErrorLimit;

    public MilkingSession(double now) => Wait(now);

    private void Wait(double now)
    {
        State = Phase.Cooldown;
        LastResult = Result.None;
        Deadline = now + 2.5 + random.NextDouble() * 2.5;
    }

    // Una sola transición por fotograma. Al vencer la ventana se registra
    // exactamente un fallo, aunque se pulse en ese mismo fotograma.
    public bool Step(double now, int? choice = null)
    {
        switch (State)
        {
            case Phase.Cooldown:
                if (now >= Deadline)
                {
                    ActiveUdder = random.Next(UdderCount);
                    State = Phase.ActiveWindow;
                    Deadline = now + WindowSeconds;
                }
                else if (choice.HasValue) Resolve(Result.Early, now);
                else return false;
                break;
            case Phase.ActiveWindow:
                if (now >= Deadline) Resolve(Result.Timeout, now);
                else if (choice.HasValue)
                    Resolve(choice == ActiveUdder ? Result.Milked : Result.Wrong, now);
                else return false;
                break;
            case Phase.Resolved:
                if (now < Deadline) return false;
                if (Failed || Attempts >= AttemptLimit) State = Phase.Ended;
                else Wait(now);
                break;
            default:
                return false;
        }
        return true;
    }

    private void Resolve(Result result, double now)
    {
        Attempts++;
        if (result != Result.Milked) Errors++;
        LastResult = result;
        ActiveUdder = -1;
        State = Phase.Resolved;
        Deadline = now + FeedbackSeconds;
    }
}
