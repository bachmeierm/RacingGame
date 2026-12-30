using System.Numerics;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;

namespace RacingGame.Simulation.Roadside;

/// <summary>A roadside object at its place on the ground.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Pose">The center of its collision box. The front is +Z.</param>
public readonly record struct StandingObject(RoadsideKind Kind, Pose Pose)
{
    /// <summary>Half of the edge lengths of the collision box.</summary>
    public Vector3 HalfSize => GetHalfSize(Kind);

    /// <returns>True if a car cannot knock it over.</returns>
    public static bool IsSolid(RoadsideKind kind) =>
        kind is RoadsideKind.CityLantern or RoadsideKind.StreetLamp or RoadsideKind.HarborLamp;

    /// <summary>Half of the edge lengths of the collision box. The arms of lamps are not part of it.</summary>
    public static Vector3 GetHalfSize(RoadsideKind kind) => kind switch
    {
        RoadsideKind.LeftCurveSign or RoadsideKind.RightCurveSign => new Vector3(0.4f, 0.8f, 0.05f),
        RoadsideKind.WarningBoard => new Vector3(0.18f, 0.6f, 0.1f),
        RoadsideKind.Lantern or RoadsideKind.CityLantern => new Vector3(0.08f, 2.75f, 0.08f),
        RoadsideKind.StreetLamp => new Vector3(0.1f, 4f, 0.1f),
        RoadsideKind.HarborLamp => new Vector3(0.12f, 5.5f, 0.12f),
        RoadsideKind.TrashCan => new Vector3(0.3f, 0.55f, 0.35f),
        RoadsideKind.NewspaperBox => new Vector3(0.25f, 0.6f, 0.22f),
        RoadsideKind.Bench => new Vector3(0.9f, 0.42f, 0.3f),
        RoadsideKind.Hydrant => new Vector3(0.18f, 0.42f, 0.18f),
        RoadsideKind.StreetSign => new Vector3(0.3f, 1.25f, 0.05f),
        RoadsideKind.Fence => new Vector3(1f, 0.55f, 0.04f),
        RoadsideKind.Barrel => new Vector3(0.3f, 0.45f, 0.3f),
        RoadsideKind.Planter => new Vector3(0.45f, 0.45f, 0.45f),
        RoadsideKind.ShelterFrame => new Vector3(2f, 1.25f, 0.7f),
        RoadsideKind.ShelterWall => new Vector3(1.85f, 1.05f, 0.05f),
        RoadsideKind.StallFrame => new Vector3(1.4f, 1.2f, 0.7f),
        RoadsideKind.StallTable => new Vector3(1.2f, 0.5f, 0.45f),
        RoadsideKind.PoliceBarrier => new Vector3(0.6f, 0.5f, 0.12f),
        RoadsideKind.TunnelLamp => new Vector3(0.22f, 0.08f, 0.9f),
        RoadsideKind.GatePlank => new Vector3(0.48f, 0.6f, 0.05f),
        RoadsideKind.BreakerPost => new Vector3(0.14f, 1.9f, 0.14f),
        RoadsideKind.BreakerRack => new Vector3(2.4f, 0.1f, 1f),
        RoadsideKind.BreakerPipe => new Vector3(2.2f, 0.18f, 0.18f),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, message: null)
    };

    /// <summary>Puts objects upright on the road or the terrain.</summary>
    /// <param name="objects">The objects.</param>
    /// <param name="road">The road.</param>
    /// <param name="terrain">The terrain with the road cut into it.</param>
    public static StandingObject[] Place(ReadOnlySpan<RoadsideObject> objects, Road road, HeightField terrain)
    {
        var result = new StandingObject[objects.Length];

        for (var i = 0; i < result.Length; i++)
        {
            ref readonly var item = ref objects[i];
            var ground = new WorldPosition(item.X, GetGroundHeight(item.X, item.Z, road, terrain), item.Z);
            var orientation = Quaternion.CreateFromAxisAngle(
                Vector3.UnitY, float.DegreesToRadians(item.YawDegrees));

            result[i] = new StandingObject(
                item.Kind, new Pose(ground + Vector3.UnitY * GetHalfSize(item.Kind).Y, orientation));
        }

        return result;
    }

    private static double GetGroundHeight(double x, double z, Road road, HeightField terrain)
    {
        // Outside of the terrain lies the endless ground at height 0.
        terrain.TryGetHeight(x, z, out var height);

        // Close to the road, the terrain is nearly as high as the road.
        ref readonly var sample = ref road.Samples[road.FindClosestSample(new WorldPosition(x, height, z))];

        return RoadProfile.TryGetSurfaceHeight(sample, x, z, out var surface) ? Math.Max(surface, height) : height;
    }
}
