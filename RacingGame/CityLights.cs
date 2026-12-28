using System.Numerics;
using RacingGame.Rendering;

namespace RacingGame;

/// <summary>
/// Creates the coastal city that is visible from the canyon. Only its lights exist: streets that climb the hills,
/// towers in the center and a promenade. The same seed always gives the same city.
/// </summary>
internal static class CityLights
{
    private const int Seed = 4711;

    // North of the canyon, across the bay.
    private const double CityX = -500;
    private const double CityZ = -6300;

    private const float HalfWidth = 3200f;
    private const float HalfDepth = 1700f;
    private const float StreetSpacing = 130f;
    private const float LampSpacing = 38f;
    private const int TowerCount = 90;

    private static readonly Vector3 Sodium = new Vector3(1f, 0.5f, 0.16f) * 14f;
    private static readonly Vector3 White = new Vector3(0.95f, 0.95f, 1f) * 12f;
    private static readonly Vector3 WarmWindow = new Vector3(1f, 0.74f, 0.42f) * 7f;
    private static readonly Vector3 ColdWindow = new Vector3(0.7f, 0.85f, 1f) * 7f;
    private static readonly Vector3 Beacon = new Vector3(1f, 0.05f, 0.03f) * 25f;

    // The city is known for its neon signs.
    private static readonly Vector3[] Neon =
    [
        new Vector3(1f, 0.08f, 0.55f) * 22f,
        new Vector3(0.08f, 0.8f, 1f) * 22f,
        new Vector3(0.55f, 0.15f, 1f) * 22f
    ];

    public static Coast Create()
    {
        var random = new Random(Seed);
        var lights = new List<CityLight>();

        AddStreets(random, lights);
        AddTowers(random, lights);
        AddPromenade(lights);

        return new Coast(CityX, CityZ, [.. lights]);
    }

    private static void AddStreets(Random random, List<CityLight> lights)
    {
        for (var x = -HalfWidth; x <= HalfWidth; x += LampSpacing)
        {
            for (var z = -HalfDepth; z <= HalfDepth; z += LampSpacing)
            {
                var isAvenue = MathF.Abs(MathF.IEEERemainder(x, StreetSpacing)) < LampSpacing / 2f;
                var isStreet = MathF.Abs(MathF.IEEERemainder(z, StreetSpacing)) < LampSpacing / 2f;

                // The city gets thinner towards its edge.
                var density = 1f - new Vector2(x / HalfWidth, z / HalfDepth * 0.8f).LengthSquared();

                if (!(isAvenue || isStreet) || random.NextSingle() > density * 1.1f)
                {
                    continue;
                }

                var position = Bend(x + Vary(random, 6f), z + Vary(random, 6f));
                var color = random.NextSingle() < 0.8f ? Sodium : White;
                lights.Add(new CityLight(position + new Vector3(0f, 8f, 0f), 1.3f, color * (1f + Vary(random, 0.5f))));
            }
        }
    }

    private static void AddTowers(Random random, List<CityLight> lights)
    {
        for (var i = 0; i < TowerCount; i++)
        {
            // Two averaged random numbers put most towers in the center, close to the sea.
            var x = (random.NextSingle() + random.NextSingle() - 1f) * 1300f;
            var z = 600f + (random.NextSingle() + random.NextSingle() - 1f) * 800f;
            var closeness = 1f - MathF.Min(MathF.Abs(x) / 1300f, 1f);
            var height = 40f + 230f * closeness * random.NextSingle();
            var foot = Bend(x, z);
            var halfWidth = 10f + 8f * random.NextSingle();
            var window = random.NextSingle() < 0.6f ? WarmWindow : ColdWindow;

            for (var y = 6f; y < height; y += 9f)
            {
                for (var side = -1; side <= 1; side++)
                {
                    if (random.NextSingle() < 0.55f)
                    {
                        lights.Add(new CityLight(
                            foot + new Vector3(side * halfWidth, y, 0f), 1.8f, window * (1f + Vary(random, 0.5f))));
                    }
                }
            }

            if (height > 150f)
            {
                lights.Add(new CityLight(foot + new Vector3(0f, height + 8f, 0f), 2.5f, Beacon));
            }

            if (random.NextSingle() < 0.45f)
            {
                var sign = new Vector3(0f, height * (0.4f + 0.5f * random.NextSingle()), halfWidth);
                lights.Add(new CityLight(foot + sign, 4.5f, Neon[random.Next(Neon.Length)]));
            }
        }
    }

    /// <summary>A bright line along the sea, which shows where the city ends.</summary>
    private static void AddPromenade(List<CityLight> lights)
    {
        for (var x = -HalfWidth * 0.9f; x <= HalfWidth * 0.9f; x += 28f)
        {
            lights.Add(new CityLight(new Vector3(x, 6f, Coast.ShoreDistance - 160f), 1.5f, White));
        }
    }

    /// <returns>A position on the hills behind the city, on slightly curved streets.</returns>
    private static Vector3 Bend(float x, float z)
    {
        var bentX = x + 90f * MathF.Sin(z / 520f);
        var bentZ = MathF.Min(z + 70f * MathF.Sin(x / 610f), Coast.ShoreDistance - 180f);
        var climb = MathF.Max(400f - bentZ, 0f) / (HalfDepth + 400f);

        return new Vector3(bentX, 260f * climb * climb * (0.7f + 0.3f * MathF.Sin(x / 450f)), bentZ);
    }

    private static float Vary(Random random, float amount) => (random.NextSingle() * 2f - 1f) * amount;
}
