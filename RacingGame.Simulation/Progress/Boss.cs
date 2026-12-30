using System.Numerics;
using RacingGame.Simulation.Drivers;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Races;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Progress;

/// <summary>
/// Mara, whom the player has to beat twice. She waits in the city for a race through several zones. Whoever has won it
/// finds her at the foot of the canyon, where she accepts a duel.
/// </summary>
public sealed class Boss
{
    // In the city, she stands on the sidewalk next to the start, this far from the edge of the street and behind the
    // line, in meters.
    private const float SidewalkDistance = 1.3f;
    private const int SamplesBehindLine = 8;

    // The place at the right edge of the canyon, before its end and beside the way of the player, in meters.
    private const int SamplesBeforeEnd = 40;
    private const float EdgeDistance = 1.2f;

    // Whoever stands this close can challenge her, in meters and m/s.
    private const float MeetingDistance = 12f;
    private const float StopSpeed = 2f;

    private readonly Road canyon;
    private readonly Race race;
    private readonly StreetRaces? streetRaces;
    private readonly Vehicle player;
    private readonly Vehicle mara;
    private readonly Pose canyonPose;
    private readonly Pose cityPose;
    private bool hasShownEntrance;

    /// <param name="canyon">The road of the duel. It ends in the quarter.</param>
    /// <param name="race">The duel.</param>
    /// <param name="streetRaces">Contains her race, or null without one.</param>
    /// <param name="map">The streets of her race, or null without one.</param>
    /// <param name="player">The car of the player.</param>
    /// <param name="mara">Her car, which is the opponent in the race.</param>
    /// <param name="career">Decides whether she accepts, and receives the victory.</param>
    public Boss(
        Road canyon,
        Race race,
        StreetRaces? streetRaces,
        RoadMap? map,
        Vehicle player,
        Vehicle mara,
        Career career)
    {
        this.canyon = canyon;
        this.streetRaces = streetRaces;
        this.race = race;
        this.player = player;
        this.mara = mara;
        Career = career;

        ref readonly var sample = ref canyon.Samples[Math.Max(canyon.Samples.Length - 1 - SamplesBeforeEnd, 0)];
        var pose = sample.GetPose(Vehicle.RecoveryHeight);
        canyonPose = pose with { Position = pose.Position + sample.Right * (sample.Width / 2f - EdgeDistance) };
        cityPose = streetRaces == null || map == null ? canyonPose : GetCityPose(streetRaces, map) ?? canyonPose;
        Return();
    }

    public Career Career { get; }

    /// <summary>Where she waits.</summary>
    public WorldPosition Position => WaitingPose.Position;

    /// <summary>Whether she stands there now.</summary>
    public bool IsWaiting => race.Duel == null && Entrance == null && streetRaces is not { IsBossDriving: true };

    /// <summary>Her entrance before the duel while it is shown, otherwise null.</summary>
    public BossEntrance? Entrance { get; private set; }

    /// <summary>Whether the player stands next to her while she waits.</summary>
    public bool IsPlayerClose =>
        IsWaiting && player.Body.LinearVelocity.Length() < StopSpeed &&
        (player.Body.Pose.Position - Position).Length() < MeetingDistance;

    private Pose WaitingPose => Career.IsDuelUnlocked ? canyonPose : cityPose;

    /// <summary>Must be called before every step of the world. Allocates memory at the start of a duel.</summary>
    /// <returns>True if the player was moved.</returns>
    public bool Step()
    {
        if (streetRaces != null)
        {
            streetRaces.OffersBossRace = Career is { IsMaraUnlocked: true, IsDuelUnlocked: false };

            if (streetRaces.IsBossDriving)
            {
                return false;
            }
        }

        if (Entrance != null)
        {
            if (Entrance.IsOver)
            {
                return StartDuel();
            }

            Entrance.Step();
            return false;
        }

        if (race.Duel == null)
        {
            // She has driven away after her race and nobody has seen her any more.
            if (!mara.IsActive)
            {
                Return();
            }

            mara.Input = Driver.Waiting;
            return false;
        }

        race.Update();

        if (race.Duel is { Phase: DuelPhase.Finished, HasWon: true })
        {
            Career.BeatMara();
        }

        return false;
    }

    /// <summary>
    /// Starts a duel if she accepts it, or continues the current one. The first one begins with her entrance, which
    /// this skips. During a round, it gives the duel up. Allocates memory for a new duel.
    /// </summary>
    /// <returns>True if the player was moved.</returns>
    public bool TryContinue()
    {
        if (Entrance != null)
        {
            return StartDuel();
        }

        if (race.Duel == null)
        {
            if (!IsPlayerClose || !Career.IsDuelUnlocked)
            {
                return false;
            }

            if (!hasShownEntrance)
            {
                hasShownEntrance = true;
                Entrance = new BossEntrance(canyon, player, mara);

                return true;
            }
        }

        var wasMoved = race.Continue();
        ReturnAfterDuel();

        return wasMoved;
    }

    /// <summary>Ends the duel without a winner.</summary>
    public void GiveUp()
    {
        Entrance = null;
        race.GiveUp();
        ReturnAfterDuel();
    }

    /// <summary>Must be called after the player was put back on the road.</summary>
    /// <param name="playerSample">The sample of the canyon where the player stands.</param>
    public void OnPlayerRecovered(int playerSample)
    {
        streetRaces?.ReleaseBoss();
        race.OnPlayerRecovered(playerSample);
        ReturnAfterDuel();
    }

    private static Pose? GetCityPose(StreetRaces streetRaces, RoadMap map)
    {
        foreach (var offered in streetRaces.Events)
        {
            if (offered.Plan.IsBossRace)
            {
                var place = offered.Course.Gates[0].Place;
                var sample = map.Ways[place.Way].GetSample(Math.Max(place.Sample - SamplesBehindLine, 0));
                var pose = sample.GetPose(Vehicle.RecoveryHeight);

                return pose with
                {
                    Position = pose.Position + sample.Right * (sample.Width / 2f + SidewalkDistance)
                };
            }
        }

        return null;
    }

    private bool StartDuel()
    {
        Entrance = null;

        return race.Continue();
    }

    private void Return() => mara.Reset(WaitingPose, Vector3.Zero);

    private void ReturnAfterDuel()
    {
        if (race.Duel == null)
        {
            Return();
        }
    }
}
