using System;

// Tanto la pinza como la franja usan coordenadas normalizadas de 0 a 1.
public sealed class SeedExtractionSession
{
    public enum Phase { Playing, Success, Failure, Cancelled }
    public const double GoalSeconds = 10, GraceSeconds = 3, BandWidth = .29;
    private const double PliersSpeed = .68, MaxStep = 1.0 / 120;
    private readonly Random random;
    private double legSeconds, speed, desiredSpeed, acceleration;

    public Phase State { get; private set; } = Phase.Playing;
    public int Multiplier { get; }
    public double InsideSeconds { get; private set; }
    public double OutsideSeconds { get; private set; }
    public double Indicator { get; private set; } = .5;
    public double BandCenter { get; private set; } = .5;

    public SeedExtractionSession(int anxiety, int? randomSeed = null)
    {
        Multiplier = anxiety >= 67 ? 3 : anxiety >= 34 ? 2 : 1;
        random = randomSeed.HasValue ? new Random(randomSeed.Value) : new Random();
    }

    public bool Step(double deltaSeconds, bool held)
    {
        // Los pasos cortos evitan saltarse la franja al bajar los FPS. La ansiedad
        // acelera sólo su trayectoria, nunca la pinza ni los dos cronómetros.
        while (deltaSeconds > 0 && State == Phase.Playing)
        {
            double dt = Math.Min(MaxStep, deltaSeconds);
            Indicator = Math.Clamp(Indicator + (held ? PliersSpeed : -PliersSpeed) * dt, 0, 1);
            for (int i = 0; i < Multiplier; i++) MoveBand(dt);
            if (TrackContact(dt, Math.Abs(Indicator - BandCenter) <= BandWidth * .5)) return true;
            deltaSeconds -= dt;
        }
        return false;
    }

    // Sólo la transición al resultado autoriza una transacción de inventario.
    public bool TrackContact(double seconds, bool inside)
    {
        if (State != Phase.Playing || seconds <= 0) return false;
        if (inside)
        {
            OutsideSeconds = 0;
            InsideSeconds += seconds;
            if (InsideSeconds < GoalSeconds - 1e-9) return false;
            InsideSeconds = GoalSeconds;
            State = Phase.Success;
        }
        else
        {
            OutsideSeconds += seconds;
            if (OutsideSeconds < GraceSeconds - 1e-9) return false;
            OutsideSeconds = GraceSeconds;
            State = Phase.Failure;
        }
        return true;
    }

    public void Abort()
    {
        if (State == Phase.Playing) State = Phase.Cancelled;
    }

    private double Range(double min, double max) => min + (max - min) * random.NextDouble();

    private void MoveBand(double seconds)
    {
        if (legSeconds <= 0)
        {
            // Tramos de duración variable con pausas breves, giros y aceleraciones.
            if (desiredSpeed != 0 && random.NextDouble() < .24)
            {
                speed = desiredSpeed = 0;
                legSeconds = Range(.24, .62);
            }
            else
            {
                int direction = BandCenter < .22 ? 1 : BandCenter > .78 ? -1 : random.Next(2) * 2 - 1;
                desiredSpeed = direction * Range(.10, .21);
                acceleration = Range(.32, 1.25);
                legSeconds = Range(.52, 1.6);
            }
        }
        legSeconds -= seconds;
        double change = acceleration * seconds;
        speed += Math.Clamp(desiredSpeed - speed, -change, change);
        const double edge = BandWidth * .5;
        BandCenter = Math.Clamp(BandCenter + speed * seconds, edge, 1 - edge);
        if (BandCenter == edge || BandCenter == 1 - edge)
        {
            speed = -speed;
            desiredSpeed = -desiredSpeed;
        }
    }
}
