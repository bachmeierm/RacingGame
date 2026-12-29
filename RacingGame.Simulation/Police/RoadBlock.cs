using System.Numerics;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Roadside;
using RacingGame.Simulation.Traffic;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Police;

/// <summary>
/// Police cars across a street ahead of the player. They always leave a gap that is wide enough for a car. Light
/// barriers fill it, which everybody can break through.
/// </summary>
public sealed class RoadBlock
{
    /// <summary>The number of cars and barriers that the largest road block needs.</summary>
    public const int MaxCars = 2;

    public const int MaxBarriers = 6;

    // How far the cars stand on the sidewalk, and the width of a street from which on two of them fit, in meters.
    private const float SidewalkShare = 0.3f;
    private const float MinWidthForTwo = 10.5f;

    private const float BarrierSpacing = 1.35f;

    // Beside the nails, a lane of this width stays free of them. Shorter strips are not worth it. In meters.
    private const float FreeLane = 2.75f;
    private const float MinStripLength = 0.8f;

    // How long a road block waits for the player in seconds.
    private const float WaitTime = 30f;

    // Road blocks stand this far away from junctions, and need this much free space in meters.
    private const float JunctionMargin = 15f;
    private const float FreeDistance = 15f;

    private readonly RoadMap map;
    private readonly GameWorld world;
    private readonly Vehicle player;
    private readonly PoliceSettings settings;
    private readonly PoliceCar[] cars;
    private readonly int firstBarrier;
    private readonly Random random;
    private RoadSample place;
    private float age;
    private SpikeStrip? spikes;

    /// <param name="map">The streets.</param>
    /// <param name="world">The world, whose roadside contains <see cref="CreateBarriers"/>.</param>
    /// <param name="player">The car to stop.</param>
    /// <param name="settings">Where road blocks appear.</param>
    /// <param name="cars">The cars that only block roads.</param>
    /// <param name="random">Decides where road blocks appear.</param>
    internal RoadBlock(
        RoadMap map, GameWorld world, Vehicle player, PoliceSettings settings, PoliceCar[] cars, Random random)
    {
        this.map = map;
        this.world = world;
        this.player = player;
        this.settings = settings;
        this.cars = cars;
        this.random = random;
        firstBarrier = world.Roadside.Length - MaxBarriers;

        if (firstBarrier < 0 || world.Roadside[firstBarrier].Kind != RoadsideKind.PoliceBarrier)
        {
            throw new ArgumentException("The roadside has to end with the barriers of the police.", nameof(world));
        }
    }

    public bool IsActive { get; private set; }

    /// <summary>The middle of the street. Only valid while there is a road block.</summary>
    public WorldPosition Position => place.Center;

    /// <summary>The nails on the street, or null if there are none.</summary>
    public SpikeStrip? Spikes => spikes;

    /// <returns>The barriers, which must be the last objects beside the road. They only appear in road blocks.</returns>
    public static StandingObject[] CreateBarriers()
    {
        var result = new StandingObject[MaxBarriers];
        Array.Fill(
            result,
            new StandingObject(RoadsideKind.PoliceBarrier, new Pose(default, Quaternion.Identity)));

        return result;
    }

    /// <summary>Tries to block a street that the player may reach soon, out of sight. Needs several calls.</summary>
    /// <param name="hasSpikes">Whether nails lie on a part of the street, if it is wide enough.</param>
    /// <returns>True if there is a new road block.</returns>
    internal bool TryAppear(bool hasSpikes)
    {
        if (IsActive || !TryFindPlace(out var found) || !IsFree(found.Center) ||
            Visibility.CanSee(world, player.Body.Pose.Position, found.Center))
        {
            return false;
        }

        place = found;
        age = 0f;
        IsActive = true;
        Build(hasSpikes);

        return true;
    }

    /// <summary>Must be called once in every step.</summary>
    internal void Step()
    {
        age += PhysicsWorld.TimeStep;
    }

    /// <summary>Clears the street when the road block is not needed any more and nobody can see it.</summary>
    /// <param name="isPursuit">Whether the player is still hunted.</param>
    internal void TryVanish(bool isPursuit)
    {
        var position = player.Body.Pose.Position;

        if (!IsActive || (isPursuit && age < WaitTime) ||
            (position - Position).Length() < settings.MinDistance || Visibility.CanSee(world, position, Position))
        {
            return;
        }

        IsActive = false;
        spikes = null;

        foreach (var car in cars)
        {
            car.Vanish();
        }

        for (var i = 0; i < MaxBarriers; i++)
        {
            world.RemoveRoadside(firstBarrier + i);
        }
    }

    private void Build(bool hasSpikes)
    {
        var length = player.Settings.BodyLength;
        var carCount = place.Width < MinWidthForTwo ? 1 : 2;
        var edge = place.Width / 2f + SidewalkShare;
        var isFirstLeft = random.Next(2) == 0;
        var (gapStart, gapEnd) = (-place.Width / 2f, place.Width / 2f);

        for (var i = 0; i < carCount; i++)
        {
            var isLeft = (i == 0) == isFirstLeft;
            cars[i].Block(GetPose(isLeft ? -edge + length / 2f : edge - length / 2f, Vehicle.RecoveryHeight, turn: true));

            if (isLeft)
            {
                gapStart = -edge + length;
            }
            else
            {
                gapEnd = edge - length;
            }
        }

        var stripLength = gapEnd - gapStart - FreeLane;

        if (hasSpikes && stripLength > MinStripLength)
        {
            // The part that looks open has the nails. The barriers fill the safe lane.
            var isStripLeft = random.Next(2) == 0;
            var stripStart = isStripLeft ? gapStart : gapEnd - stripLength;
            spikes = new SpikeStrip(
                GetPose(stripStart + stripLength / 2f, height: 0f, turn: false), stripLength / 2f);
            (gapStart, gapEnd) = isStripLeft ? (gapStart + stripLength, gapEnd) : (gapStart, gapEnd - stripLength);
        }

        var height = StandingObject.GetHalfSize(RoadsideKind.PoliceBarrier).Y;
        var count = Math.Min((int)((gapEnd - gapStart) / BarrierSpacing), MaxBarriers);

        for (var i = 0; i < count; i++)
        {
            var across = (gapStart + gapEnd) / 2f + (i - (count - 1) / 2f) * BarrierSpacing;
            world.PlaceRoadside(firstBarrier + i, GetPose(across, height, turn: false));
        }
    }

    /// <param name="across">The distance to the right of the middle of the street in meters.</param>
    /// <param name="height">The height above the street.</param>
    /// <param name="turn">Whether to stand across the street.</param>
    private Pose GetPose(float across, float height, bool turn)
    {
        var pose = place.GetPose(height);
        var rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn ? MathF.PI / 2f : 0f);

        return new Pose(pose.Position + place.Right * across, pose.Orientation * rotation);
    }

    /// <summary>Drives a random way in thought, like the player could.</summary>
    private bool TryFindPlace(out RoadSample result)
    {
        result = default;
        var start = map.Find(player.Body.Pose.Position, player.Body.LinearVelocity);
        var way = start.Way;
        var distance = map.Ways[way].GetSample(start.Sample).Distance +
                       float.Lerp(settings.MinDistance, settings.MaxDistance, random.NextSingle());

        while (map.IsStreet(way) && distance > map.Ways[way].Length)
        {
            distance -= map.Ways[way].Length;
            var ways = map.GetWaysAfter(way);
            var next = ways[random.Next(ways.Length)];

            if (next == RoadMap.GetOpposite(way))
            {
                return false;
            }

            way = next;
        }

        var length = map.Ways[way].Length;

        if (!map.IsStreet(way) || map.IsDeadEnd(way) ||
            distance < JunctionMargin || distance > length - JunctionMargin)
        {
            return false;
        }

        result = map.Ways[way].GetSample((int)(distance / length * (map.Ways[way].SampleCount - 1)));

        return true;
    }

    private bool IsFree(WorldPosition position)
    {
        foreach (var vehicle in world.Vehicles)
        {
            if (vehicle.IsActive && (vehicle.Body.Pose.Position - position).Length() < FreeDistance)
            {
                return false;
            }
        }

        return true;
    }
}
