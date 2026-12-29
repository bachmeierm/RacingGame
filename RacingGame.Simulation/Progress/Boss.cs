using System.Numerics;
using RacingGame.Simulation.Drivers;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Races;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Progress;

/// <summary>Mara, who waits at the foot of the canyon and accepts a duel from everybody with enough respect.</summary>
public sealed class Boss
{
    // The place at the right edge of the road, before its end and beside the way of the player, in meters.
    private const int SamplesBeforeEnd = 40;
    private const float EdgeDistance = 1.2f;

    // Whoever stands this close can challenge her, in meters and m/s.
    private const float MeetingDistance = 12f;
    private const float StopSpeed = 2f;

    private readonly Race race;
    private readonly Vehicle player;
    private readonly Vehicle mara;
    private readonly Pose waitingPose;

    /// <param name="canyon">The road of the duel. It ends in the quarter.</param>
    /// <param name="race">The duel.</param>
    /// <param name="player">The car of the player.</param>
    /// <param name="mara">Her car, which is the opponent in the race.</param>
    /// <param name="respect">Decides whether she accepts, and receives the victory.</param>
    public Boss(Road canyon, Race race, Vehicle player, Vehicle mara, Respect respect)
    {
        this.race = race;
        this.player = player;
        this.mara = mara;
        Respect = respect;

        ref readonly var sample = ref canyon.Samples[Math.Max(canyon.Samples.Length - 1 - SamplesBeforeEnd, 0)];
        var pose = sample.GetPose(Vehicle.RecoveryHeight);
        waitingPose = pose with { Position = pose.Position + sample.Right * (sample.Width / 2f - EdgeDistance) };
        Return();
    }

    public Respect Respect { get; }

    /// <summary>Where she waits.</summary>
    public WorldPosition Position => waitingPose.Position;

    /// <summary>Whether the player stands next to her while she waits. Her car is also used in sprints.</summary>
    public bool IsPlayerClose =>
        race.Duel == null && player.Body.LinearVelocity.Length() < StopSpeed &&
        IsAtMeetingPlace(player) && IsAtMeetingPlace(mara);

    /// <summary>Must be called before every step of the world, unless she is needed somewhere else.</summary>
    public void Step()
    {
        if (race.Duel == null)
        {
            mara.Input = Driver.Waiting;
            return;
        }

        race.Update();

        if (race.Duel is { Phase: DuelPhase.Finished, HasWon: true })
        {
            Respect.BeatMara();
        }
    }

    /// <summary>
    /// Starts a duel if she accepts it, or continues the current one. During a round, it gives the duel up. Allocates
    /// memory for a new duel.
    /// </summary>
    /// <returns>True if the player was moved.</returns>
    public bool TryContinue()
    {
        if (race.Duel == null && !(IsPlayerClose && Respect.IsMaraUnlocked))
        {
            return false;
        }

        var wasMoved = race.Continue();
        ReturnAfterDuel();

        return wasMoved;
    }

    /// <summary>Ends the duel without a winner.</summary>
    public void GiveUp()
    {
        race.GiveUp();
        ReturnAfterDuel();
    }

    /// <summary>Must be called after the player was put back on the road.</summary>
    /// <param name="playerSample">The sample of the canyon where the player stands.</param>
    public void OnPlayerRecovered(int playerSample)
    {
        race.OnPlayerRecovered(playerSample);
        ReturnAfterDuel();
    }

    /// <summary>Puts her back at her place.</summary>
    public void Return() => mara.Reset(waitingPose, Vector3.Zero);

    private bool IsAtMeetingPlace(Vehicle vehicle) =>
        (vehicle.Body.Pose.Position - waitingPose.Position).Length() < MeetingDistance;

    private void ReturnAfterDuel()
    {
        if (race.Duel == null)
        {
            Return();
        }
    }
}
