using System.Numerics;

namespace RacingGame.Cars;

/// <summary>Calculates a wheel, which looks the same from both sides. It rolls around X.</summary>
internal static class WheelShape
{
    /// <summary>In meters. Other sizes are stretched.</summary>
    public const float Radius = 0.33f;

    private const int SegmentCount = 28;
    private const float RimRadius = 0.235f;

    // Distance from the middle of the wheel and radius: tread, side, edge of the rim, its inner side and its hub.
    private static readonly (float X, float Radius, CarMaterial Material)[] Profile =
    [
        (0f, Radius, CarMaterial.Rubber),
        (0.085f, Radius, CarMaterial.Rubber),
        (0.112f, Radius - 0.02f, CarMaterial.Rubber),
        (0.12f, 0.27f, CarMaterial.Rubber),
        (0.112f, RimRadius, CarMaterial.Metal),
        (0.1f, RimRadius - 0.018f, CarMaterial.Shadow),
        (0.02f, RimRadius - 0.03f, CarMaterial.Shadow),
        (0.02f, 0f, CarMaterial.Shadow)
    ];

    public static CarShape Create(RimDesign rim)
    {
        var builder = new CarShapeBuilder();

        for (var i = 0; i < Profile.Length - 1; i++)
        {
            AddRing(builder, i, Profile[i].Radius == RimRadius ? rim.Lip : Profile[i].Material);
        }

        foreach (var side in (ReadOnlySpan<float>)[-1f, 1f])
        {
            AddRim(builder, rim, side);
        }

        return builder.Build();
    }

    /// <summary>Adds the spokes, the hub and the brake disc on one side.</summary>
    private static void AddRim(CarShapeBuilder builder, RimDesign rim, float side)
    {
        const float length = RimRadius - 0.012f;
        var lean = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -side * rim.Depth / length);
        var outwards = Quaternion.CreateFromAxisAngle(Vector3.UnitY, side * MathF.PI / 2f);

        for (var i = 0; i < 2 * rim.SpokePairCount; i++)
        {
            var angle = MathF.Tau * (i / 2) / rim.SpokePairCount + (i % 2 == 0 ? -rim.Spread : rim.Spread);
            var rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, angle);
            var center = new Vector3(side * (0.098f - rim.Depth / 2f), length / 2f, 0f);
            builder.AddBox(
                Vector3.Transform(center, rotation),
                new Vector3(0.01f, length / 2f, rim.HalfWidth),
                rotation * lean,
                rim.Spokes);
        }

        builder.AddTurned(
            new Vector3(side * 0.07f, 0f, 0f),
            outwards,
            [
                (0f, 0.052f, rim.Spokes), (0.02f, 0.045f, rim.Spokes),
                (0.024f, 0.02f, CarMaterial.Smoked), (0.024f, 0f, CarMaterial.Smoked)
            ]);
        builder.AddTurned(
            new Vector3(side * 0.03f, 0f, 0f),
            outwards,
            [(0f, 0.165f, CarMaterial.Disc), (0.012f, 0.165f, CarMaterial.Disc), (0.012f, 0.09f, CarMaterial.Shadow)]);
    }

    private static void AddRing(CarShapeBuilder builder, int index, CarMaterial material)
    {
        var (start, end) = (Profile[index], Profile[index + 1]);

        for (var i = 0; i < SegmentCount; i++)
        {
            builder.AddMirroredQuad(
                GetPoint(index, start, i),
                GetPoint(index + 1, end, i),
                GetPoint(index + 1, end, i + 1),
                GetPoint(index, start, i + 1),
                material);
        }
    }

    private static SurfacePoint GetPoint(int index, (float X, float Radius, CarMaterial Material) ring, int segment)
    {
        var before = Profile[Math.Max(index - 1, 0)];
        var after = Profile[Math.Min(index + 1, Profile.Length - 1)];
        var (sine, cosine) = MathF.SinCos(MathF.Tau * segment / SegmentCount);
        var normal = Vector3.Normalize(new Vector3(before.Radius - after.Radius, after.X - before.X, 0f));

        return new SurfacePoint(
            new Vector3(ring.X, ring.Radius * cosine, ring.Radius * sine),
            new Vector3(normal.X, normal.Y * cosine, normal.Y * sine));
    }
}
