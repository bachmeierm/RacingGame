using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Police;

/// <summary>The rules of a pursuit, independent of how the police drives.</summary>
/// <param name="settings">When a pursuit starts and ends.</param>
public sealed class Pursuit(PoliceSettings settings)
{
    private float timeSinceSeen;
    private float caughtTime;

    public PursuitState State { get; private set; }

    /// <summary>Where the police believes the player to be. Only valid during a pursuit.</summary>
    public WorldPosition LastKnownPosition { get; private set; }

    /// <summary>How close the player is to being caught, from 0 to 1.</summary>
    public float CaughtProgress => Math.Min(caughtTime / settings.CaughtTime, 1f);

    /// <summary>How close the player is to having escaped, from 0 to 1.</summary>
    public float EscapeProgress { get; private set; }

    /// <summary>Whether the police has lost the player, who is in a hiding place.</summary>
    public bool IsHidden { get; private set; }

    /// <summary>Must be called once in every step.</summary>
    /// <param name="observation">What the police knows.</param>
    /// <param name="heatLevel">The more it wants the player, the longer it searches.</param>
    public PursuitEvent Step(in PoliceObservation observation, int heatLevel)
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
        IsHidden = observation.IsHidden && State == PursuitState.Search;
        UpdateEscape(observation.Distance > settings.EscapeDistance, heatLevel);

        if (caughtTime >= settings.CaughtTime)
        {
            End();
            return PursuitEvent.Caught;
        }

        if (EscapeProgress >= 1f)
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
        EscapeProgress = 0f;
        IsHidden = false;
    }

    private void UpdateEscape(bool isAway, int heatLevel)
    {
        if (IsHidden || isAway)
        {
            var time = settings.EscapeTime + settings.EscapeTimePerHeatLevel * (heatLevel - 1);
            var speed = IsHidden ? settings.HidingFactor : 1f;
            EscapeProgress = Math.Min(EscapeProgress + speed * PhysicsWorld.TimeStep / time, 1f);
        }
        else if (State == PursuitState.Chase)
        {
            // Somebody who only comes close unseen keeps the progress. Otherwise, a long search would hardly ever end.
            EscapeProgress = 0f;
        }
    }
}
