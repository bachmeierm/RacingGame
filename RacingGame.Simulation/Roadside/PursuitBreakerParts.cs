using System.Numerics;
using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Roadside;

/// <summary>
/// The parts of a pursuit breaker: a high rack with pipes beside a road. When a car knocks over one of its posts,
/// everything falls onto the road.
/// </summary>
public static class PursuitBreakerParts
{
    public const int PostCount = 2;

    /// <summary>The number of objects. The posts come first.</summary>
    public const int Count = PostCount + 1 + PipeCount;

    private const int PipeCount = 9;
    private const int PipesPerLayer = 5;

    // From the middle to a post along the road.
    private const float PostDistance = 1.7f;

    /// <param name="ground">The middle of the rack on the ground. The front is the road.</param>
    public static StandingObject[] Create(Pose ground)
    {
        var post = StandingObject.GetHalfSize(RoadsideKind.BreakerPost);
        var rack = StandingObject.GetHalfSize(RoadsideKind.BreakerRack);
        var pipe = StandingObject.GetHalfSize(RoadsideKind.BreakerPipe);
        var result = new StandingObject[Count];
        var top = 2f * post.Y;

        for (var i = 0; i < PostCount; i++)
        {
            result[i] = CreatePart(RoadsideKind.BreakerPost, new Vector3((i * 2 - 1) * PostDistance, post.Y, 0f));
        }

        result[PostCount] = CreatePart(RoadsideKind.BreakerRack, new Vector3(0f, top + rack.Y, 0f));
        top += 2f * rack.Y;

        for (var i = 0; i < PipeCount; i++)
        {
            // The upper layer lies in the gaps of the lower one.
            var layer = i / PipesPerLayer;
            var column = i % PipesPerLayer - (PipesPerLayer - 1 - layer) / 2f;
            result[PostCount + 1 + i] = CreatePart(
                RoadsideKind.BreakerPipe,
                new Vector3(0f, top + pipe.Y * (1f + 1.8f * layer), column * 2.05f * pipe.Z));
        }

        return result;

        StandingObject CreatePart(RoadsideKind kind, Vector3 offset) =>
            new(kind, new Pose(ground.Position + Vector3.Transform(offset, ground.Orientation), ground.Orientation));
    }
}
