using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;

namespace RacingGame;

/// <summary>Places boxes relative to an object beside the road.</summary>
/// <param name="pose">The center and orientation of the object.</param>
/// <param name="cameraPosition">The origin of the boxes.</param>
/// <param name="instances">Receives the boxes.</param>
internal ref struct RoadsideWriter(in Pose pose, WorldPosition cameraPosition, Span<BoxInstance> instances)
{
    private readonly Span<BoxInstance> instances = instances;
    private readonly Vector3 center = pose.Position - cameraPosition;
    private readonly Quaternion orientation = pose.Orientation;

    /// <summary>The number of boxes so far.</summary>
    public int Count { get; private set; }

    public void Add(
        Vector3 offset,
        Vector3 halfSize,
        Vector3 color,
        float reflection = 0f,
        Quaternion? rotation = null,
        Vector3 emission = default,
        Vector3? stripeColor = null)
    {
        instances[Count++] = new BoxInstance(
            center + Vector3.Transform(offset, orientation),
            orientation * (rotation ?? Quaternion.Identity),
            halfSize,
            color,
            stripeColor ?? color,
            emission,
            reflection);
    }
}
