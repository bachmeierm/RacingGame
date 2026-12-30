using System.Numerics;
using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Roads;

/// <summary>Puts pillars below bridges, but never onto another road.</summary>
public static class BridgePillars
{
    private const float Distance = 26f;
    private const float Thickness = 1.1f;

    // As a share of the lanes, so that the edge of the bridge overhangs.
    private const float WidthShare = 0.55f;

    // The lower side of the road, and how deep the pillar stands in the ground.
    private const float DeckThickness = 0.45f;
    private const float BuriedDepth = 1.5f;

    // Lower bridges rest on the slopes at their ends.
    private const float MinHeight = 2.5f;

    // Between a pillar and the edge of another road.
    private const float Clearance = 2f;

    /// <param name="roads">All roads.</param>
    /// <param name="terrain">The terrain with the roads cut into it.</param>
    public static StaticBox[] Create(IReadOnlyList<Road> roads, HeightField terrain)
    {
        var result = new List<StaticBox>();

        foreach (var road in roads)
        {
            var samples = road.Samples;
            var last = float.NegativeInfinity;

            for (var i = 0; i < samples.Length; i++)
            {
                if (samples[i].Structure != RoadStructure.Bridge || samples[i].Distance - last < Distance ||
                    CreatePillar(samples[i], terrain) is not { } pillar || IsOnRoad(pillar, roads, road))
                {
                    continue;
                }

                result.Add(pillar);
                last = samples[i].Distance;
            }
        }

        return [.. result];
    }

    private static StaticBox? CreatePillar(in RoadSample sample, HeightField terrain)
    {
        var place = sample.Center;

        if (!terrain.TryGetHeight(place.X, place.Z, out var ground) || place.Y - ground < MinHeight)
        {
            return null;
        }

        var top = place.Y - DeckThickness;
        var bottom = ground - BuriedDepth;
        var pose = new Pose(
            place with { Y = (top + bottom) / 2 },
            Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(-sample.Forward.X, -sample.Forward.Z)));

        return new StaticBox(
            pose, new Vector3(sample.Width * WidthShare / 2f, (float)(top - bottom) / 2f, Thickness / 2f));
    }

    private static bool IsOnRoad(in StaticBox pillar, IReadOnlyList<Road> roads, Road own)
    {
        foreach (var road in roads)
        {
            foreach (ref readonly var sample in road.Samples)
            {
                var offset = sample.Center - pillar.Pose.Position;
                var reach = pillar.HalfSize.X + Clearance + MathF.Max(
                    RoadProfile.GetSurfaceEdge(sample, isLeft: true),
                    RoadProfile.GetSurfaceEdge(sample, isLeft: false));

                // The road on top of the pillar is above it. A spiral can also cross itself.
                var isAbove = road == own && sample.Center.Y > pillar.Pose.Position.Y + pillar.HalfSize.Y;

                if (!isAbove && offset.X * offset.X + offset.Z * offset.Z < reach * reach)
                {
                    return true;
                }
            }
        }

        return false;
    }
}
