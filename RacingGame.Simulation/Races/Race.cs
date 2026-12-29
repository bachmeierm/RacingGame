using System.Numerics;
using RacingGame.Simulation.Drivers;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Races;

/// <summary>
/// The player and an opponent on a road. Without a duel, both drive freely and the opponent starts together with the
/// player.
/// </summary>
public sealed class Race
{
    // The distance between the cars at the start in samples of the road, less at its ends.
    private const int StartDistance = 25;
    private const int MinStartDistance = 8;

    // Where the chaser starts a duel. Leaves some road behind the car.
    private const int DuelStartSample = 10;

    // The distance from the leader at the start of a duel to the start line in samples.
    private const int StartLineDistance = 10;

    // A duel needs at least this distance between start and finish in meters.
    private const float MinDuelLength = 200f;

    private static readonly DriverOrder Stop = DriverOrder.FollowLine with { MaxSpeed = 0f };

    private readonly Road road;
    private readonly GameWorld world;
    private readonly Vehicle player;
    private readonly Vehicle opponentVehicle;
    private readonly Opponent opponent;

    // Knows where the player is, and stops the car after a round.
    private readonly Driver playerDriver;
    private DuelSettings duelSettings;
    private bool startsBehind;
    private bool hasStarted;

    /// <param name="road">The road to race on.</param>
    /// <param name="world">The world with both cars.</param>
    /// <param name="player">The car of the player.</param>
    /// <param name="opponent">The car of the opponent.</param>
    /// <param name="driverSettings">How the opponent drives.</param>
    /// <param name="duelSettings">The rules of a duel.</param>
    public Race(
        Road road,
        GameWorld world,
        Vehicle player,
        Vehicle opponent,
        DriverSettings driverSettings,
        DuelSettings duelSettings)
    {
        this.road = road;
        this.world = world;
        this.player = player;
        this.duelSettings = duelSettings;
        opponentVehicle = opponent;

        var line = new RacingLine(road, opponent.Settings, driverSettings);
        this.opponent = new Opponent(opponent, player, line, driverSettings);
        playerDriver = new Driver(player, line);
        FinishSample = FindFinish();
    }

    /// <summary>The current duel, or null while driving freely.</summary>
    public Duel? Duel { get; private set; }

    /// <summary>The sample of the road in front of both cars at the start of a duel.</summary>
    public int StartLineSample => Math.Min(
        DuelStartSample + StartDistance + StartLineDistance, road.Samples.Length - 1);

    /// <summary>The sample of the road where a round ends.</summary>
    public int FinishSample { get; private set; }

    /// <summary>The distance from the player to the finish in meters.</summary>
    public float RemainingDistance => MathF.Max(FinishDistance - playerDriver.Tracker.Distance, 0f);

    /// <summary>
    /// Whether the player may get back on the road. Not in the breaks of a duel, where the points could get lost by
    /// accident.
    /// </summary>
    public bool CanRecover => Duel is not { Phase: DuelPhase.Countdown or DuelPhase.Intermission };

    private float FinishDistance => playerDriver.Tracker.Line.Points[^1].Distance - duelSettings.FinishBeforeEnd;

    /// <returns>Where the opponent waits for a player who stands at a sample of the road.</returns>
    /// <param name="road">The road.</param>
    /// <param name="playerSample">The sample of the player.</param>
    /// <param name="isBehind">The preferred side of the player. Without enough room, it is the other one.</param>
    public static Pose GetOpponentPose(Road road, int playerSample, bool isBehind)
    {
        var last = road.Samples.Length - 1;
        var hasRoom = (isBehind ? playerSample : last - playerSample) >= MinStartDistance;
        var distance = isBehind == hasRoom ? -StartDistance : StartDistance;
        var index = Math.Clamp(playerSample + distance, 0, last);

        return road.Samples[index].GetPose(Vehicle.RecoveryHeight);
    }

    /// <summary>Changes how the opponent drives. Allocates memory.</summary>
    public void Apply(DriverSettings settings)
    {
        var line = new RacingLine(road, opponentVehicle.Settings, settings);
        opponent.Apply(line, settings);
        playerDriver.Tracker.Line = line;
        FinishSample = FindFinish();
    }

    /// <summary>Changes the rules, also of the current duel.</summary>
    public void Apply(DuelSettings settings)
    {
        duelSettings = settings;
        FinishSample = FindFinish();

        if (Duel != null)
        {
            Duel.Settings = settings;
        }
    }

    /// <summary>
    /// Starts a duel or its next round. During a round, it gives the duel up. Allocates memory for a new duel.
    /// </summary>
    /// <returns>False if the road is too short for a duel.</returns>
    public bool Continue()
    {
        switch (Duel?.Phase)
        {
            case DuelPhase.Countdown or DuelPhase.Racing:
                GiveUp();
                return true;

            case DuelPhase.Intermission:
                Duel.StartSecondRound();
                break;

            default:
                if (FinishDistance < road.Samples[DuelStartSample + StartDistance].Distance + MinDuelLength)
                {
                    return false;
                }

                Duel = new Duel(duelSettings);
                break;
        }

        PlaceForDuel(Duel.IsPlayerChasing);
        return true;
    }

    /// <summary>Starts the duel again with its first round. Allocates memory.</summary>
    public void Restart()
    {
        Duel = null;
        Continue();
    }

    /// <summary>Ends the duel. Both cars stand on the road where the player is.</summary>
    public void GiveUp()
    {
        Duel = null;
        StartFreely(playerDriver.Closest);
    }

    /// <summary>Changes on which side of the player the opponent starts while driving freely.</summary>
    public void SwitchOrder()
    {
        startsBehind = !startsBehind;
    }

    /// <summary>
    /// Must be called after the player was put back on the road. In a round of a duel, the opponent drives on.
    /// Otherwise, a duel ends and the opponent waits next to the player.
    /// </summary>
    /// <param name="playerSample">The sample of the road where the player stands.</param>
    public void OnPlayerRecovered(int playerSample)
    {
        if (Duel is { Phase: DuelPhase.Racing })
        {
            opponent.OnRivalMoved();
            playerDriver.Tracker.Find();
            return;
        }

        Duel = null;
        PlaceOpponent(GetOpponentPose(road, playerSample, startsBehind));
        world.RestoreTrack();
    }

    /// <summary>Puts the opponent back at the start after it was needed somewhere else.</summary>
    public void OnOpponentReturned()
    {
        PlaceOpponent(road.Samples[DuelStartSample + StartDistance].GetPose(Vehicle.RecoveryHeight));
    }

    /// <summary>
    /// Applies the rules and sets the input of the opponent for the next step. Replaces that of the player while the
    /// cars have to stand.
    /// </summary>
    public void Update()
    {
        playerDriver.Tracker.Follow();

        if (Duel == null)
        {
            hasStarted |= player.Input.Throttle > 0f || player.Input.Boost;
            UpdateOpponent(hasStarted);
            return;
        }

        Duel.Step(GetSituation());

        switch (Duel.Phase)
        {
            case DuelPhase.Countdown:
                player.Input = Driver.Waiting;
                UpdateOpponent(drives: false);
                break;

            case DuelPhase.Racing:
                UpdateOpponent(drives: true);
                break;

            default:
                playerDriver.Update(Stop);
                opponent.Stop();
                break;
        }
    }

    private int FindFinish()
    {
        var points = playerDriver.Tracker.Line.Points;
        var index = points.Length - 1;

        while (index > 0 && points[index - 1].Distance >= FinishDistance)
        {
            index--;
        }

        return index;
    }

    private void UpdateOpponent(bool drives)
    {
        if (drives)
        {
            opponent.Update();
        }
        else
        {
            opponentVehicle.Input = Driver.Waiting;
        }
    }

    private DuelSituation GetSituation()
    {
        var playerTracker = playerDriver.Tracker;
        var opponentTracker = opponent.Tracker;
        var lead = playerTracker.Distance - opponentTracker.Distance;
        var length = (player.Settings.BodyLength + opponentVehicle.Settings.BodyLength) / 2f;

        return new DuelSituation(
            MathF.CopySign(MathF.Max(MathF.Abs(lead) - length, 0f), lead),
            MathF.Max(playerTracker.Distance, opponentTracker.Distance) >= FinishDistance,
            playerTracker.IsBelowRoad,
            opponentTracker.IsBelowRoad);
    }

    private void PlaceForDuel(bool isPlayerChasing)
    {
        var chaser = road.Samples[DuelStartSample].GetPose(Vehicle.RecoveryHeight);
        var leader = road.Samples[DuelStartSample + StartDistance].GetPose(Vehicle.RecoveryHeight);

        player.Reset(isPlayerChasing ? chaser : leader, Vector3.Zero);
        PlaceOpponent(isPlayerChasing ? leader : chaser);
        world.RestoreTrack();
    }

    private void StartFreely(int playerSample)
    {
        player.Reset(road.Samples[playerSample].GetPose(Vehicle.RecoveryHeight), Vector3.Zero);
        PlaceOpponent(GetOpponentPose(road, playerSample, startsBehind));
        world.RestoreTrack();
    }

    private void PlaceOpponent(in Pose pose)
    {
        opponentVehicle.Reset(pose, Vector3.Zero);
        opponent.Reset();
        playerDriver.Tracker.Find();
        hasStarted = false;
    }
}
