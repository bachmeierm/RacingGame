using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Roadside;

namespace RacingGame;

/// <summary>Shows the objects beside the road, both standing and flying around, and the light of the lanterns.</summary>
internal sealed class RoadsideView(GameWorld world)
{
    /// <summary>The most lights that <see cref="WriteLights"/> writes. Every light costs time in all pixels.</summary>
    public const int MaxLights = 4;

    /// <summary>The middle of the lamp relative to the center of a lantern.</summary>
    public static readonly Vector3 LampOffset = new(0f, 2.5f, 1.4f);

    // Lanterns fade out between a share of this distance to the camera and the whole one, in meters.
    private const float FadeDistance = 220f;
    private const float FadeStartShare = 0.75f;

    private static readonly Vector3 LightColor = new(1f, 0.62f, 0.28f);

    // Down, and a little further over the road.
    private static readonly Vector3 LightDirection = Vector3.Normalize(new Vector3(0f, -1f, 0.25f));
    private static readonly float OuterCosine = MathF.Cos(float.DegreesToRadians(68f));
    private static readonly float InnerCosine = MathF.Cos(float.DegreesToRadians(20f));

    private StandingObject[]? preview;

    /// <summary>The largest number of boxes that <see cref="WriteInstances"/> writes.</summary>
    public int InstanceCapacity =>
        (Standing.Length + GameWorld.MaxFragmentCount) * RoadsideBoxes.MaxCount;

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
            if (IsStanding(i))
            {
                ref readonly var item = ref standing[i];
                count += RoadsideBoxes.Write(item.Kind, item.Pose, isLit: true, cameraPosition, instances[count..]);
            }
        }

        for (var i = 0; preview == null && i < world.Fragments.Length; i++)
        {
            ref readonly var fragment = ref world.Fragments[i];

            if (fragment.Kind == FragmentKind.RoadsideObject)
            {
                var kind = world.Roadside[fragment.Index].Kind;
                var pose = world.GetInterpolatedFragmentPose(i, interpolationAmount);
                count += RoadsideBoxes.Write(kind, pose, isLit: false, cameraPosition, instances[count..]);
            }
        }

        return count;
    }

    /// <param name="settings">How bright the lanterns are.</param>
    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="lights">Receives the lights. Needs room for <see cref="MaxLights"/>.</param>
    /// <returns>The number of lights.</returns>
    public int WriteLights(AtmosphereSettings settings, WorldPosition cameraPosition, Span<SpotLight> lights)
    {
        // The closest lanterns in ascending order. The last one has no light, it only limits how far the others reach.
        // A lantern has already faded when another one takes its place, so none of them appears suddenly.
        Span<int> closest = stackalloc int[MaxLights + 1];
        Span<float> distances = stackalloc float[MaxLights + 1];
        distances.Fill(FadeDistance);
        var count = FindClosest(cameraPosition, closest, distances);
        var fadeEnd = distances[MaxLights];
        count = Math.Min(count, MaxLights);

        for (var i = 0; i < count; i++)
        {
            var pose = Standing[closest[i]].Pose;
            var fadeStart = fadeEnd * FadeStartShare;
            var visibility = Math.Clamp((fadeEnd - distances[i]) / (fadeEnd - fadeStart), 0f, 1f);

            lights[i] = new SpotLight(
                pose.Position - cameraPosition + Vector3.Transform(LampOffset, pose.Orientation),
                Vector3.Transform(LightDirection, pose.Orientation),
                LightColor * (settings.LanternBrightness * visibility),
                settings.LanternRange,
                OuterCosine,
                InnerCosine);
        }

        return count;
    }

    private bool IsStanding(int index) => preview != null || !world.IsKnockedOver(index);

    /// <param name="cameraPosition">The position of the camera.</param>
    /// <param name="closest">Receives the indices of the closest lanterns that are on.</param>
    /// <param name="distances">Their distances. Must contain the largest allowed one everywhere.</param>
    /// <returns>The number of lanterns found.</returns>
    private int FindClosest(WorldPosition cameraPosition, Span<int> closest, Span<float> distances)
    {
        var count = 0;
        var standing = Standing;

        for (var i = 0; i < standing.Length; i++)
        {
            ref readonly var item = ref standing[i];

            if (item.Kind != RoadsideKind.Lantern || !IsStanding(i))
            {
                continue;
            }

            var distance = (item.Pose.Position - cameraPosition).Length();

            if (distance >= distances[^1])
            {
                continue;
            }

            var place = Math.Min(count, closest.Length - 1);

            for (; place > 0 && distances[place - 1] > distance; place--)
            {
                closest[place] = closest[place - 1];
                distances[place] = distances[place - 1];
            }

            closest[place] = i;
            distances[place] = distance;
            count = Math.Min(count + 1, closest.Length);
        }

        return count;
    }
}
