using System.Numerics;
using RacingGame.Simulation.Buildings;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Progress;

/// <summary>The workshop where the player saves their respect and money and works on their car.</summary>
public sealed class Hideout
{
    // The gate opens for a player who is closer, in meters.
    private const float GateDistance = 42f;

    // In seconds.
    private const float GateTime = 0.9f;

    // Cars fit below a gate that is open this far.
    private const float PassableOpening = 0.45f;

    private readonly Workshop workshop;
    private readonly Vehicle player;

    // Somebody who starts or leaves here has to drive out before they can come back.
    private bool canEnter;

    /// <param name="workshop">The building.</param>
    /// <param name="gate">Its gate, which is part of the world.</param>
    /// <param name="player">The car of the player.</param>
    public Hideout(Workshop workshop, TriangleMesh gate, Vehicle player)
    {
        this.workshop = workshop;
        this.player = player;
        Gate = gate;
        Gate.IsSolid = true;
    }

    /// <summary>The middle of the floor, facing the gate.</summary>
    public Pose Pose => workshop.Floor;

    /// <summary>Where a car stands in the workshop. It faces the gate.</summary>
    public Pose StartPose => Pose with { Position = Pose.Position + Vector3.UnitY * Vehicle.RecoveryHeight };

    /// <summary>From 0 for a closed gate to 1.</summary>
    public float GateOpening { get; private set; }

    /// <summary>Whether the car stands in the workshop and does not drive.</summary>
    public bool IsOccupied { get; private set; }

    /// <summary>Whether the player waits in front of the gate in vain, because the police hunts them.</summary>
    public bool IsLocked { get; private set; }

    private TriangleMesh Gate { get; }

    /// <summary>Moves the gate and lets the player in. Must be called once in every step.</summary>
    /// <param name="isHunted">Whether the police hunts the player.</param>
    /// <param name="isRacing">Whether the player drives a race.</param>
    /// <returns>True if the player has just entered. The car stands in the middle then.</returns>
    public bool Step(bool isHunted, bool isRacing)
    {
        var position = player.Body.Pose.Position;
        var isInTheWay = workshop.IsInTheWay(position);
        var isWelcome = !isHunted && !isRacing;
        canEnter |= !isInTheWay;
        IsLocked = isHunted && workshop.IsInDriveway(position);

        // Whoever hides here is not safe, because the gate stays open.
        var opens = !IsOccupied &&
                    (isInTheWay || (isWelcome && (position - Pose.Position).Length() < GateDistance));
        var change = PhysicsWorld.TimeStep / GateTime;
        GateOpening = Math.Clamp(GateOpening + (opens ? change : -change), 0f, 1f);
        Gate.IsSolid = GateOpening < PassableOpening;

        if (!canEnter || !isWelcome || !workshop.HasEntered(position))
        {
            return false;
        }

        Enter();

        return true;
    }

    /// <summary>Puts the car into the workshop, no matter where it is.</summary>
    public void Enter()
    {
        canEnter = false;
        IsOccupied = true;
        player.Reset(StartPose, Vector3.Zero);
    }

    /// <summary>Opens the gate again. The car can drive.</summary>
    public void Leave()
    {
        IsOccupied = false;
    }
}
