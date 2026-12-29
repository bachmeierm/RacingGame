using System.Numerics;

namespace RacingGame.Cars;

/// <summary>Calculates a wheel, which looks the same from both sides. It rolls around X.</summary>
internal static class WheelShape
{
    /// <summary>In meters. Other sizes are stretched.</summary>
    public const float Radius = 0.33f;

    private const int SegmentCount = 28;
    private const int SpokeCount = 5;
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

    public static CarShape Create()
    {
        var builder = new CarShapeBuilder();

        for (var i = 0; i < Profile.Length - 1; i++)
        {
            AddRing(builder, i);
        }

        for (var i = 0; i < SpokeCount; i++)
        {
            var rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.Tau * i / SpokeCount);

            foreach (var side in (ReadOnlySpan<float>)[-1f, 1f])
            {
                var center = Vector3.Transform(new Vector3(side * 0.09f, RimRadius / 2f, 0f), rotation);
                builder.AddBox(center, new Vector3(0.012f, RimRadius / 2f, 0.024f), rotation, CarMaterial.Metal);
            }
        }

        return builder.Build();
    }

    private static void AddRing(CarShapeBuilder builder, int index)
    {
        var (start, end) = (Profile[index], Profile[index + 1]);

        for (var i = 0; i < SegmentCount; i++)
        {
            builder.AddMirroredQuad(
                GetPoint(index, start, i),
                GetPoint(index + 1, end, i),
                GetPoint(index + 1, end, i + 1),
                GetPoint(index, start, i + 1),
                start.Material);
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
