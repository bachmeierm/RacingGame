using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Police;

/// <summary>The rules of a pursuit, independent of how the police drives.</summary>
/// <param name="settings">When a pursuit starts and ends.</param>
public sealed class Pursuit(PoliceSettings settings)
{
    private float timeSinceSeen;
    private float caughtTime;
    private float escapeTime;

    public PursuitState State { get; private set; }

    /// <summary>Where the police believes the player to be. Only valid during a pursuit.</summary>
    public WorldPosition LastKnownPosition { get; private set; }

    /// <summary>How close the player is to being caught, from 0 to 1.</summary>
    public float CaughtProgress => Math.Min(caughtTime / settings.CaughtTime, 1f);

    /// <summary>How close the player is to having escaped, from 0 to 1.</summary>
    public float EscapeProgress => Math.Min(escapeTime / settings.EscapeTime, 1f);

    /// <summary>Must be called once in every step.</summary>
    public PursuitEvent Step(in PoliceObservation observation)
    {
        if (State == PursuitState.None)
        {
            if (!observation.IsSeen || !observation.HasOffended)
            {
                return PursuitEvent.None;
            }

            State = PursuitState.Chase;
            LastKnownPosition = observation.Position;
            return PursuitEvent.Started;
        }

        timeSinceSeen = observation.IsSeen ? 0f : timeSinceSeen + PhysicsWorld.TimeStep;
        State = timeSinceSeen <= settings.MemoryTime ? PursuitState.Chase : PursuitState.Search;

        if (State == PursuitState.Chase)
        {
            LastKnownPosition = observation.Position;
        }

        var isHeld = observation.Distance < settings.CaughtDistance &&
                     observation.Speed < settings.CaughtSpeedKmh / 3.6f;
        caughtTime = isHeld ? caughtTime + PhysicsWorld.TimeStep : 0f;
        escapeTime = observation.Distance > settings.EscapeDistance ? escapeTime + PhysicsWorld.TimeStep : 0f;

        if (caughtTime >= settings.CaughtTime)
        {
            End();
            return PursuitEvent.Caught;
        }

        if (escapeTime >= settings.EscapeTime)
        {
            End();
            return PursuitEvent.Escaped;
        }

        return PursuitEvent.None;
    }

    /// <summary>Ends the pursuit without a result.</summary>
    public void End()
    {
        State = PursuitState.None;
        timeSinceSeen = 0f;
        caughtTime = 0f;
        escapeTime = 0f;
    }
}
