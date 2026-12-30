using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roadside;

namespace RacingGame;

/// <summary>The look of the objects beside the road, assembled from boxes.</summary>
internal static class RoadsideBoxes
{
    /// <summary>The largest number of boxes of one object.</summary>
    public const int MaxCount = 9;

    // Makes signs light up at the end of the headlights.
    private const float SignReflection = 12f;

    private const int StripesPerBoard = 4;

    // Darker than real paint, otherwise headlights would wash out the symbols from close up.
    private static readonly Vector3 White = new(0.4f, 0.4f, 0.4f);
    private static readonly Vector3 Red = new(0.4f, 0.01f, 0.01f);
    private static readonly Vector3 Steel = new(0.1f, 0.1f, 0.11f);
    private static readonly Vector3 Rubber = new(0.02f, 0.02f, 0.022f);
    private static readonly Vector3 LampGlow = new Vector3(1f, 0.6f, 0.25f) * 14f;

    private static readonly Vector3 StreetLampGlow = new Vector3(1f, 0.9f, 0.75f) * 14f;

    private static readonly Vector3 HarborLampGlow = new Vector3(0.65f, 0.95f, 1.05f) * 16f;

    private static readonly Quaternion RisingArm = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 4f);
    private static readonly Quaternion FallingArm = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -MathF.PI / 4f);

    // The stripes of a box follow each other along its Z axis, which has to point up here. X points to the front.
    private static readonly Quaternion StripesUpwards =
        Quaternion.CreateFromAxisAngle(Vector3.UnitX, -MathF.PI / 2f) *
        Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -MathF.PI / 2f);

    // The same for boards that lie on their side.
    private static readonly Quaternion StripesSideways =
        Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2f);

    /// <param name="kind">What to draw.</param>
    /// <param name="pose">The center and orientation of its collision box.</param>
    /// <param name="isLit">Whether a lamp is on.</param>
    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="instances">Receives up to <see cref="MaxCount"/> boxes.</param>
    /// <returns>The number of boxes.</returns>
    public static int Write(
        RoadsideKind kind,
        in Pose pose,
        bool isLit,
        WorldPosition cameraPosition,
        Span<BoxInstance> instances)
    {
        var writer = new RoadsideWriter(pose, cameraPosition, instances);

        switch (kind)
        {
            case RoadsideKind.LeftCurveSign:
                AddCurveSign(ref writer, side: -1f);
                break;

            case RoadsideKind.RightCurveSign:
                AddCurveSign(ref writer, side: 1f);
                break;

            case RoadsideKind.WarningBoard:
                AddWarningBoard(ref writer);
                break;

            case RoadsideKind.Lantern or RoadsideKind.CityLantern:
                AddLantern(ref writer, isLit);
                break;

            case RoadsideKind.StreetLamp:
                AddStreetLamp(ref writer, isLit);
                break;

            case RoadsideKind.HarborLamp:
                AddHarborLamp(ref writer, isLit);
                break;

            case RoadsideKind.TunnelLamp:
                writer.Add(new Vector3(0f, 0.03f, 0f), new Vector3(0.22f, 0.05f, 0.9f), Steel);
                AddTunnelLampLight(ref writer, isLit);
                break;

            case RoadsideKind.GatePlank:
                PropBoxes.AddGatePlank(ref writer, isLit);
                break;

            case RoadsideKind.BreakerPost:
                PropBoxes.AddBreakerPost(ref writer);
                break;

            case RoadsideKind.BreakerRack:
                PropBoxes.AddBreakerRack(ref writer, isLit);
                break;

            case RoadsideKind.BreakerPipe:
                PropBoxes.AddBreakerPipe(ref writer);
                break;

            case RoadsideKind.SmallTree:
                // Drawn with the other plants.
                break;

            case RoadsideKind.PoliceBarrier:
                AddPoliceBarrier(ref writer);
                break;

            case RoadsideKind.TrashCan:
                PropBoxes.AddTrashCan(ref writer);
                break;

            case RoadsideKind.NewspaperBox:
                PropBoxes.AddNewspaperBox(ref writer);
                break;

            case RoadsideKind.Bench:
                PropBoxes.AddBench(ref writer);
                break;

            case RoadsideKind.Hydrant:
                PropBoxes.AddHydrant(ref writer);
                break;

            case RoadsideKind.StreetSign:
                PropBoxes.AddStreetSign(ref writer);
                break;

            case RoadsideKind.Fence:
                PropBoxes.AddFence(ref writer);
                break;

            case RoadsideKind.Barrel:
                PropBoxes.AddBarrel(ref writer);
                break;

            case RoadsideKind.Planter:
                PropBoxes.AddPlanter(ref writer);
                break;

            case RoadsideKind.ShelterFrame:
                PropBoxes.AddShelterFrame(ref writer, isLit);
                break;

            case RoadsideKind.ShelterWall:
                PropBoxes.AddShelterWall(ref writer, isLit);
                break;

            case RoadsideKind.StallFrame:
                PropBoxes.AddStallFrame(ref writer, isLit);
                break;

            case RoadsideKind.StallTable:
                PropBoxes.AddStallTable(ref writer);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, message: null);
        }

        return writer.Count;
    }

    /// <summary>Draws only the shining part of a lamp, and nothing of all other objects.</summary>
    /// <param name="kind">What to draw.</param>
    /// <param name="pose">The center and orientation of its collision box.</param>
    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="instances">Receives up to one box.</param>
    /// <returns>The number of boxes.</returns>
    public static int WriteLamp(
        RoadsideKind kind,
        in Pose pose,
        WorldPosition cameraPosition,
        Span<BoxInstance> instances)
    {
        var writer = new RoadsideWriter(pose, cameraPosition, instances);

        if (kind is RoadsideKind.Lantern or RoadsideKind.CityLantern)
        {
            AddLanternLight(ref writer, isLit: true);
        }
        else if (kind == RoadsideKind.StreetLamp)
        {
            AddStreetLampLight(ref writer, isLit: true);
        }
        else if (kind == RoadsideKind.HarborLamp)
        {
            AddHarborLampLight(ref writer, isLit: true);
        }
        else if (kind == RoadsideKind.TunnelLamp)
        {
            AddTunnelLampLight(ref writer, isLit: true);
        }

        return writer.Count;
    }

    private static void AddTunnelLampLight(ref RoadsideWriter writer, bool isLit) => writer.Add(
        new Vector3(0f, -0.04f, 0f),
        new Vector3(0.16f, 0.03f, 0.85f),
        White,
        emission: isLit ? LampGlow : Vector3.Zero);

    /// <param name="writer">Receives the boxes.</param>
    /// <param name="side">1 for an arrow to the right as the driver sees it, -1 for one to the left.</param>
    private static void AddCurveSign(ref RoadsideWriter writer, float side)
    {
        // The post continues into the ground, which may be slanted.
        writer.Add(new Vector3(0f, -0.1f, -0.02f), new Vector3(0.035f, 0.85f, 0.02f), Steel);
        writer.Add(new Vector3(0f, 0.4f, 0.015f), new Vector3(0.4f, 0.4f, 0.015f), Steel);
        writer.Add(new Vector3(0f, 0.4f, 0.035f), new Vector3(0.38f, 0.38f, 0.005f), White, SignReflection);

        // Both arms overlap at the tip, where their corners meet in a point.
        var armHalfSize = new Vector3(0.26f, 0.1f, 0.005f);
        var armOffset = new Vector3(0f, 0.113f, 0.045f);
        var (upper, lower) = side > 0f ? (FallingArm, RisingArm) : (RisingArm, FallingArm);
        writer.Add(new Vector3(0f, 0.4f, 0f) + armOffset, armHalfSize, Red, SignReflection, upper);
        writer.Add(
            new Vector3(0f, 0.4f, 0f) + armOffset with { Y = -armOffset.Y }, armHalfSize, Red, SignReflection, lower);
    }

    private static void AddWarningBoard(ref RoadsideWriter writer)
    {
        const float bottom = -0.45f;
        const float stripeHeight = 1.05f / StripesPerBoard;

        writer.Add(new Vector3(0f, -0.55f, 0f), new Vector3(0.18f, 0.08f, 0.1f), Rubber);

        for (var i = 0; i < StripesPerBoard; i++)
        {
            writer.Add(
                new Vector3(0f, bottom + (i + 0.5f) * stripeHeight, 0f),
                new Vector3(0.02f, 0.14f, stripeHeight / 2f),
                White,
                SignReflection,
                StripesUpwards,
                stripeColor: Red);
        }
    }

    private static void AddPoliceBarrier(ref RoadsideWriter writer)
    {
        const float stripeWidth = 1.2f / StripesPerBoard;

        for (var i = 0; i < StripesPerBoard; i++)
        {
            writer.Add(
                new Vector3(-0.6f + (i + 0.5f) * stripeWidth, 0.32f, 0f),
                new Vector3(0.02f, 0.14f, stripeWidth / 2f),
                White,
                SignReflection,
                StripesSideways,
                stripeColor: Red);
        }

        writer.Add(new Vector3(-0.5f, -0.15f, 0f), new Vector3(0.03f, 0.35f, 0.12f), Steel);
        writer.Add(new Vector3(0.5f, -0.15f, 0f), new Vector3(0.03f, 0.35f, 0.12f), Steel);
    }

    private static void AddLantern(ref RoadsideWriter writer, bool isLit)
    {
        writer.Add(new Vector3(0f, -0.1f, 0f), new Vector3(0.06f, 2.85f, 0.06f), Steel);
        writer.Add(new Vector3(0f, 2.7f, 0.65f), new Vector3(0.04f, 0.04f, 0.7f), Steel);
        writer.Add(new Vector3(0f, 2.7f, LampLights.LanternOffset.Z), new Vector3(0.14f, 0.06f, 0.3f), Steel);
        AddLanternLight(ref writer, isLit);
    }

    private static void AddLanternLight(ref RoadsideWriter writer, bool isLit) => writer.Add(
        new Vector3(0f, 2.63f, LampLights.LanternOffset.Z),
        new Vector3(0.11f, 0.02f, 0.26f),
        White,
        emission: isLit ? LampGlow : Vector3.Zero);

    private static void AddStreetLamp(ref RoadsideWriter writer, bool isLit)
    {
        writer.Add(new Vector3(0f, -0.1f, 0f), new Vector3(0.08f, 4.1f, 0.08f), Steel);
        writer.Add(new Vector3(0f, 4f, 1.05f), new Vector3(0.05f, 0.05f, 1.1f), Steel);
        writer.Add(new Vector3(0f, 4f, LampLights.StreetLampOffset.Z), new Vector3(0.18f, 0.07f, 0.45f), Steel);
        AddStreetLampLight(ref writer, isLit);
    }

    private static void AddStreetLampLight(ref RoadsideWriter writer, bool isLit) => writer.Add(
        new Vector3(0f, 3.92f, LampLights.StreetLampOffset.Z),
        new Vector3(0.15f, 0.02f, 0.4f),
        White,
        emission: isLit ? StreetLampGlow : Vector3.Zero);

    private static void AddHarborLamp(ref RoadsideWriter writer, bool isLit)
    {
        writer.Add(new Vector3(0f, -0.1f, 0f), new Vector3(0.1f, 5.6f, 0.1f), Steel);
        writer.Add(new Vector3(0f, 5.4f, 0.55f), new Vector3(0.05f, 0.05f, 0.6f), Steel);
        writer.Add(new Vector3(0f, 5.4f, LampLights.HarborLampOffset.Z), new Vector3(0.45f, 0.09f, 0.3f), Steel);
        AddHarborLampLight(ref writer, isLit);
    }

    private static void AddHarborLampLight(ref RoadsideWriter writer, bool isLit) => writer.Add(
        new Vector3(0f, 5.3f, LampLights.HarborLampOffset.Z),
        new Vector3(0.4f, 0.02f, 0.25f),
        White,
        emission: isLit ? HarborLampGlow : Vector3.Zero);
}
