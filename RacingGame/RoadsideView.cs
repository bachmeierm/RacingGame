using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Roadside;

namespace RacingGame;

/// <summary>Shows the objects beside the road, standing or flying around.</summary>
internal sealed class RoadsideView(GameWorld world)
{
    // Further away, only the light of a lamp is visible, but not its pole.
    private const float PoleDistance = 350f;

    // Lower things are too small to be seen from further away.
    private const float LowDistance = 180f;
    private const float MaxLowHalfHeight = 0.7f;

    private StandingObject[]? preview;

    /// <summary>The largest number of boxes that <see cref="WriteInstances"/> writes.</summary>
    public int InstanceCapacity =>
        CountBoxes(Standing) + GameWorld.MaxFragmentCount * RoadsideBoxes.MaxCount;

    private ReadOnlySpan<StandingObject> Standing => preview ?? world.Roadside;

    /// <summary>Shows other objects instead of those in the world.</summary>
    public void Preview(StandingObject[] objects)
    {
        preview = objects;
    }

    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="interpolationAmount">The time between the last two steps of the simulation, from 0 to 1.</param>
    /// <param name="instances">Needs room for <see cref="InstanceCapacity"/>.</param>
    /// <returns>The number of boxes.</returns>
    public int WriteInstances(WorldPosition cameraPosition, float interpolationAmount, Span<BoxInstance> instances)
    {
        var count = 0;
        var standing = Standing;

        for (var i = 0; i < standing.Length; i++)
        {
            ref readonly var item = ref standing[i];

            if (IsStanding(i))
            {
                var maxDistance = item.HalfSize.Y < MaxLowHalfHeight ? LowDistance : PoleDistance;
                var isFar = (item.Pose.Position - cameraPosition).LengthSquared() > maxDistance * maxDistance;
                count += isFar
                    ? RoadsideBoxes.WriteLamp(item.Kind, item.Pose, cameraPosition, instances[count..])
                    : RoadsideBoxes.Write(item.Kind, item.Pose, isLit: true, cameraPosition, instances[count..]);
            }
            else if ((item.Pose.Position - cameraPosition).LengthSquared() < LowDistance * LowDistance)
            {
                count += BrokenBoxes.WriteStump(item, cameraPosition, instances[count..]);
            }
        }

        for (var i = 0; preview == null && i < world.Fragments.Length; i++)
        {
            ref readonly var fragment = ref world.Fragments[i];

            if (fragment.Kind == FragmentKind.RoadsideObject)
            {
                var kind = world.Roadside[fragment.Index].Kind;
                var pose = world.GetInterpolatedFragmentPose(i, interpolationAmount);
                count += BrokenBoxes.Write(kind, pose, cameraPosition, instances[count..]);
            }
            else if (fragment.Kind == FragmentKind.LampHead)
            {
                var kind = world.Roadside[fragment.Index].Kind;
                var pose = world.GetInterpolatedFragmentPose(i, interpolationAmount);
                count += RoadsideBoxes.WriteLampHead(kind, pose, cameraPosition, instances[count..]);
            }
        }

        return count;
    }

    private static int CountBoxes(ReadOnlySpan<StandingObject> objects)
    {
        Span<BoxInstance> boxes = stackalloc BoxInstance[RoadsideBoxes.MaxCount];
        var count = 0;

        foreach (ref readonly var item in objects)
        {
            count += Math.Max(
                RoadsideBoxes.Write(item.Kind, item.Pose, isLit: true, cameraPosition: default, boxes),
                BrokenBoxes.WriteStump(item, cameraPosition: default, boxes));
        }

        return count;
    }

    private bool IsStanding(int index) => preview != null || !world.IsKnockedOver(index);
}
