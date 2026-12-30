using System.Numerics;
using RacingGame.Simulation.Roadside;

namespace RacingGame;

/// <summary>
/// The look of the things on the sidewalks. Their front is +Z, the origin is the center of their box.
/// </summary>
internal static class PropBoxes
{
    private static readonly Vector3 Metal = new(0.12f, 0.12f, 0.13f);
    private static readonly Vector3 DarkMetal = new(0.03f, 0.032f, 0.036f);
    private static readonly Vector3 Glass = new(0.03f, 0.05f, 0.06f);
    private static readonly Vector3 Wood = new(0.16f, 0.08f, 0.035f);
    private static readonly Vector3 BinGreen = new(0.02f, 0.07f, 0.04f);
    private static readonly Vector3 HydrantRed = new(0.42f, 0.03f, 0.015f);
    private static readonly Vector3 BoxBlue = new(0.02f, 0.08f, 0.3f);
    private static readonly Vector3 BarrelBlue = new(0.02f, 0.09f, 0.16f);
    private static readonly Vector3 SignBlue = new(0.01f, 0.05f, 0.35f);
    private static readonly Vector3 White = new(0.4f, 0.4f, 0.4f);
    private static readonly Vector3 AwningRed = new(0.38f, 0.02f, 0.015f);
    private static readonly Vector3 Orange = new(0.5f, 0.17f, 0.01f);
    private static readonly Vector3 Concrete = new(0.17f, 0.165f, 0.155f);
    private static readonly Vector3 Leaves = new(0.025f, 0.05f, 0.015f);
    private static readonly Vector3 FlowerPink = new(0.5f, 0.05f, 0.2f);
    private static readonly Vector3 FlowerYellow = new(0.55f, 0.35f, 0.02f);
    private static readonly Vector3 Green = new(0.09f, 0.25f, 0.02f);

    private static readonly Vector3 PosterGlow = new Vector3(0.35f, 0.75f, 1f) * 1.6f;
    private static readonly Vector3 ShelterGlow = new Vector3(0.85f, 0.95f, 1f) * 4f;
    private static readonly Vector3 WarningGlow = new Vector3(1f, 0.5f, 0.05f) * 9f;
    private static readonly Vector3 StallGlow = new Vector3(1f, 0.62f, 0.25f) * 5f;

    private const float SignReflection = 12f;

    // Two boxes, one of them turned by this angle, look round.
    private static readonly Quaternion EighthTurn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 4f);
    private static readonly Quaternion EighthRoll = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 4f);
    private static readonly Quaternion AwningSlope = Quaternion.CreateFromAxisAngle(Vector3.UnitX, 0.22f);

    // The stripes of a box follow each other along its Z axis.
    private static readonly Quaternion Sideways = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2f);

    public static void AddTrashCan(ref RoadsideWriter writer)
    {
        writer.Add(new Vector3(0f, -0.02f, 0f), new Vector3(0.26f, 0.45f, 0.3f), BinGreen);
        writer.Add(new Vector3(0f, 0.47f, 0.01f), new Vector3(0.3f, 0.05f, 0.34f), BinGreen * 1.5f);
        writer.Add(new Vector3(0f, 0.42f, -0.34f), new Vector3(0.22f, 0.02f, 0.03f), DarkMetal);
        writer.Add(new Vector3(0f, -0.47f, -0.24f), new Vector3(0.29f, 0.09f, 0.09f), DarkMetal);
    }

    public static void AddNewspaperBox(ref RoadsideWriter writer)
    {
        writer.Add(new Vector3(0f, -0.4f, 0f), new Vector3(0.05f, 0.25f, 0.05f), DarkMetal);
        writer.Add(new Vector3(0f, 0.2f, 0f), new Vector3(0.25f, 0.38f, 0.2f), BoxBlue);
        writer.Add(new Vector3(0f, 0.28f, 0.2f), new Vector3(0.2f, 0.2f, 0.015f), White);
        writer.Add(new Vector3(0f, 0.34f, 0.216f), new Vector3(0.16f, 0.05f, 0.004f), DarkMetal);
        writer.Add(new Vector3(0f, -0.02f, 0.21f), new Vector3(0.12f, 0.02f, 0.02f), Metal);
    }

    public static void AddBench(ref RoadsideWriter writer)
    {
        writer.Add(new Vector3(-0.7f, -0.22f, 0f), new Vector3(0.04f, 0.22f, 0.24f), DarkMetal);
        writer.Add(new Vector3(0.7f, -0.22f, 0f), new Vector3(0.04f, 0.22f, 0.24f), DarkMetal);

        for (var i = 0; i < 3; i++)
        {
            writer.Add(new Vector3(0f, 0.02f, -0.1f + i * 0.16f), new Vector3(0.9f, 0.025f, 0.065f), Wood);
        }

        writer.Add(new Vector3(0f, 0.2f, -0.25f), new Vector3(0.9f, 0.06f, 0.025f), Wood);
        writer.Add(new Vector3(0f, 0.36f, -0.27f), new Vector3(0.9f, 0.06f, 0.025f), Wood);
    }

    public static void AddHydrant(ref RoadsideWriter writer)
    {
        AddRound(ref writer, new Vector3(0f, -0.1f, 0f), radius: 0.12f, halfHeight: 0.36f, HydrantRed);
        AddRound(ref writer, new Vector3(0f, 0.3f, 0f), radius: 0.15f, halfHeight: 0.05f, HydrantRed);
        writer.Add(new Vector3(0f, 0.38f, 0f), new Vector3(0.04f, 0.03f, 0.04f), White);
        writer.Add(new Vector3(0f, 0.1f, 0f), new Vector3(0.17f, 0.045f, 0.045f), White);
        writer.Add(new Vector3(0f, 0.08f, 0.12f), new Vector3(0.055f, 0.055f, 0.04f), White);
    }

    public static void AddStreetSign(ref RoadsideWriter writer)
    {
        writer.Add(new Vector3(0f, -0.1f, -0.02f), new Vector3(0.03f, 1.3f, 0.02f), Metal);
        writer.Add(new Vector3(0f, 0.95f, 0.01f), new Vector3(0.28f, 0.28f, 0.01f), White, SignReflection);
        writer.Add(new Vector3(0f, 0.95f, 0.02f), new Vector3(0.25f, 0.25f, 0.01f), SignBlue, SignReflection);

        // The letter P.
        writer.Add(new Vector3(-0.07f, 0.95f, 0.034f), new Vector3(0.03f, 0.18f, 0.004f), White, SignReflection);
        writer.Add(new Vector3(0.02f, 1.03f, 0.034f), new Vector3(0.1f, 0.1f, 0.004f), White, SignReflection);
        writer.Add(new Vector3(0.015f, 1.03f, 0.036f), new Vector3(0.05f, 0.045f, 0.004f), SignBlue, SignReflection);
    }

    public static void AddFence(ref RoadsideWriter writer)
    {
        writer.Add(new Vector3(-0.97f, -0.1f, 0f), new Vector3(0.04f, 0.65f, 0.04f), DarkMetal);
        writer.Add(new Vector3(0f, 0.4f, 0f), new Vector3(1f, 0.025f, 0.02f), DarkMetal);
        writer.Add(new Vector3(0f, -0.35f, 0f), new Vector3(1f, 0.025f, 0.02f), DarkMetal);

        for (var i = 0; i < 6; i++)
        {
            writer.Add(new Vector3(-0.7f + i * 0.28f, 0.03f, 0f), new Vector3(0.012f, 0.5f, 0.012f), DarkMetal);
        }
    }

    public static void AddBarrel(ref RoadsideWriter writer)
    {
        AddRound(ref writer, Vector3.Zero, radius: 0.27f, halfHeight: 0.45f, BarrelBlue);
        AddRound(ref writer, new Vector3(0f, 0.15f, 0f), radius: 0.29f, halfHeight: 0.02f, BarrelBlue * 1.6f);
        AddRound(ref writer, new Vector3(0f, -0.15f, 0f), radius: 0.29f, halfHeight: 0.02f, BarrelBlue * 1.6f);
    }

    public static void AddPlanter(ref RoadsideWriter writer)
    {
        writer.Add(new Vector3(0f, -0.2f, 0f), new Vector3(0.42f, 0.25f, 0.42f), Concrete);
        writer.Add(new Vector3(0f, 0.06f, 0f), new Vector3(0.45f, 0.04f, 0.45f), Concrete * 1.3f);
        writer.Add(new Vector3(0f, 0.18f, 0f), new Vector3(0.36f, 0.12f, 0.36f), Leaves);
        writer.Add(new Vector3(0f, 0.22f, 0f), new Vector3(0.28f, 0.15f, 0.28f), Leaves * 1.4f, rotation: EighthTurn);
        ReadOnlySpan<Vector3> places =
            [new(-0.2f, 0.33f, 0.14f), new(0.18f, 0.36f, 0.2f), new(0.05f, 0.39f, -0.12f), new(-0.17f, 0.35f, -0.22f)];

        for (var i = 0; i < places.Length; i++)
        {
            var color = i % 2 == 0 ? FlowerPink : FlowerYellow;
            writer.Add(places[i], new Vector3(0.075f, 0.05f, 0.075f), color, rotation: EighthTurn);
        }
    }

    public static void AddShelterFrame(ref RoadsideWriter writer, bool isLit)
    {
        AddPosts(ref writer, halfWidth: 1.93f, halfDepth: 0.62f, halfHeight: 1.25f);
        writer.Add(new Vector3(0f, 1.2f, 0f), new Vector3(2f, 0.05f, 0.7f), DarkMetal);
        writer.Add(new Vector3(0f, 1.2f, 0.7f), new Vector3(2f, 0.09f, 0.02f), SignBlue);
        writer.Add(
            new Vector3(0f, 1.14f, 0f),
            new Vector3(1.5f, 0.015f, 0.06f),
            White,
            emission: isLit ? ShelterGlow : Vector3.Zero);
    }

    /// <param name="writer">Receives the boxes.</param>
    /// <param name="isLit">Whether the poster shines.</param>
    /// <param name="hasGlass">Otherwise, only a few pieces are left in the corners of the frame.</param>
    public static void AddShelterWall(ref RoadsideWriter writer, bool isLit, bool hasGlass)
    {
        if (hasGlass)
        {
            writer.Add(new Vector3(-0.65f, 0.1f, 0f), new Vector3(1.18f, 0.9f, 0.015f), Glass);
        }
        else
        {
            writer.Add(new Vector3(-1.78f, 0.92f, 0f), new Vector3(0.2f, 0.2f, 0.01f), Glass, rotation: EighthRoll);
            writer.Add(new Vector3(0.5f, -0.72f, 0f), new Vector3(0.16f, 0.16f, 0.01f), Glass, rotation: EighthRoll);
            writer.Add(new Vector3(-1.1f, -0.79f, 0f), new Vector3(0.1f, 0.1f, 0.01f), Glass, rotation: EighthRoll);
        }

        writer.Add(new Vector3(0f, 1f, 0f), new Vector3(1.85f, 0.03f, 0.03f), Metal);
        writer.Add(new Vector3(0f, -0.82f, 0f), new Vector3(1.85f, 0.03f, 0.03f), Metal);
        writer.Add(new Vector3(-1.82f, -0.05f, 0f), new Vector3(0.03f, 1.05f, 0.03f), Metal);
        writer.Add(new Vector3(1.82f, -0.05f, 0f), new Vector3(0.03f, 1.05f, 0.03f), Metal);
        writer.Add(new Vector3(1.18f, 0.1f, 0f), new Vector3(0.6f, 0.9f, 0.045f), DarkMetal);
        writer.Add(
            new Vector3(1.18f, 0.1f, 0.045f),
            new Vector3(0.53f, 0.82f, 0.006f),
            White,
            emission: isLit ? PosterGlow : Vector3.Zero);
        writer.Add(new Vector3(1.18f, -0.25f, 0.054f), new Vector3(0.4f, 0.1f, 0.004f), DarkMetal);
        writer.Add(
            new Vector3(1.18f, 0.35f, 0.054f), new Vector3(0.22f, 0.22f, 0.004f), AwningRed, rotation: EighthRoll);
    }

    public static void AddStallFrame(ref RoadsideWriter writer, bool isLit)
    {
        AddPosts(ref writer, halfWidth: 1.3f, halfDepth: 0.6f, halfHeight: 1.1f);
        writer.Add(
            new Vector3(0f, 1.08f, 0.05f),
            new Vector3(0.75f, 0.03f, 1.4f),
            AwningRed,
            rotation: AwningSlope * Sideways,
            stripeColor: White);
        writer.Add(
            new Vector3(0f, 0.9f, 0.1f),
            new Vector3(0.9f, 0.03f, 0.03f),
            White,
            emission: isLit ? StallGlow : Vector3.Zero);
    }

    public static void AddStallTable(ref RoadsideWriter writer)
    {
        writer.Add(new Vector3(0f, -0.15f, 0f), new Vector3(1.2f, 0.35f, 0.42f), Wood);
        writer.Add(new Vector3(0f, 0.22f, 0f), new Vector3(1.2f, 0.03f, 0.45f), Wood * 1.6f);
        ReadOnlySpan<Vector3> goods = [Orange, Green, AwningRed, Orange * 1.4f];

        for (var i = 0; i < goods.Length; i++)
        {
            writer.Add(new Vector3(-0.87f + i * 0.58f, 0.32f, 0.05f), new Vector3(0.25f, 0.09f, 0.32f), goods[i]);
        }
    }

    /// <summary>Three boards on two posts, and a yellow warning light in the middle.</summary>
    public static void AddGatePlank(ref RoadsideWriter writer, bool isLit)
    {
        for (var i = 0; i < 3; i++)
        {
            writer.Add(
                new Vector3(0f, -0.35f + i * 0.33f, 0.02f), new Vector3(0.48f, 0.11f, 0.02f), Wood * (1.1f + i * 0.15f));
        }

        writer.Add(new Vector3(-0.3f, -0.1f, -0.02f), new Vector3(0.04f, 0.6f, 0.03f), Wood);
        writer.Add(new Vector3(0.3f, -0.1f, -0.02f), new Vector3(0.04f, 0.6f, 0.03f), Wood);
        writer.Add(
            new Vector3(0f, 0.53f, 0f),
            new Vector3(0.07f, 0.05f, 0.05f),
            Orange,
            emission: isLit ? WarningGlow : Vector3.Zero);
    }

    /// <summary>A thin post with stripes, which shows that it breaks.</summary>
    public static void AddBreakerPost(ref RoadsideWriter writer)
    {
        const int stripeCount = 6;
        var size = StandingObject.GetHalfSize(RoadsideKind.BreakerPost);
        var stripe = size with { Y = size.Y / stripeCount };

        for (var i = 0; i < stripeCount; i++)
        {
            var color = i % 2 == 0 ? White : AwningRed;
            writer.Add(new Vector3(0f, -size.Y + stripe.Y * (2 * i + 1), 0f), stripe, color);
        }

        // Continues into the ground, which may be slanted.
        writer.Add(new Vector3(0f, -size.Y - 0.14f, 0f), size with { Y = 0.14f }, Concrete);
    }

    /// <summary>Two beams along the road, three across, and a warning light at each end.</summary>
    public static void AddBreakerRack(ref RoadsideWriter writer, bool isLit)
    {
        var size = StandingObject.GetHalfSize(RoadsideKind.BreakerRack);

        for (var i = -1; i <= 1; i++)
        {
            writer.Add(new Vector3(i * (size.X - 0.7f), 0.05f, 0f), new Vector3(0.07f, 0.05f, size.Z), Metal);

            if (i != 0)
            {
                writer.Add(new Vector3(0f, -0.05f, i * 0.12f), new Vector3(size.X, 0.05f, 0.06f), Metal);
                writer.Add(
                    new Vector3(i * size.X, 0f, 0f),
                    new Vector3(0.05f, 0.09f, 0.09f),
                    Orange,
                    emission: isLit ? WarningGlow : Vector3.Zero);
            }
        }
    }

    public static void AddBreakerPipe(ref RoadsideWriter writer)
    {
        var size = StandingObject.GetHalfSize(RoadsideKind.BreakerPipe);
        var side = size.Y * MathF.Sqrt(0.5f);
        var halfSize = new Vector3(size.X, side, side);
        writer.Add(Vector3.Zero, halfSize, Concrete * 1.4f);
        writer.Add(
            Vector3.Zero,
            halfSize,
            Concrete * 1.4f,
            rotation: Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 4f));
    }

    // The posts continue into the ground, which may be slanted.
    private static void AddPosts(ref RoadsideWriter writer, float halfWidth, float halfDepth, float halfHeight)
    {
        for (var i = 0; i < 4; i++)
        {
            var corner = new Vector3((i & 1) * 2 - 1, 0f, (i & 2) - 1) * new Vector3(halfWidth, 0f, halfDepth);
            writer.Add(corner - new Vector3(0f, 0.1f, 0f), new Vector3(0.035f, halfHeight, 0.035f), Metal);
        }
    }

    private static void AddRound(
        ref RoadsideWriter writer, Vector3 center, float radius, float halfHeight, Vector3 color)
    {
        // The corners of both boxes lie on the circle.
        var halfWidth = radius * MathF.Sqrt(0.5f);
        var halfSize = new Vector3(halfWidth, halfHeight, halfWidth);
        writer.Add(center, halfSize, color);
        writer.Add(center, halfSize, color, rotation: EighthTurn);
    }
}
