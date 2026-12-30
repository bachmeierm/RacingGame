using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Buildings;
using RacingGame.Simulation.Roadside;

namespace RacingGame;

/// <summary>Creates the light of everything that does not move: lanterns, street lamps, shops and signs.</summary>
internal static class LampLights
{
    private const float ShopRange = 13f;
    private const float SignRange = 24f;
    private const float PassageRange = 14f;
    private const float PaperRange = 18f;

    // Shares of the brightness of a street lamp.
    private const float HarborLampStrength = 1.8f;
    private const float ShopStrength = 0.3f;
    private const float SignStrength = 0.75f;
    private const float PassageStrength = 0.8f;
    private const float PaperStrength = 1.1f;

    private static readonly Vector3 LanternColor = new(1f, 0.62f, 0.28f);
    private static readonly Vector3 StreetLampColor = new(0.95f, 0.88f, 0.75f);
    private static readonly Vector3 HarborLampColor = new(0.62f, 0.95f, 1.05f);
    private static readonly Vector3 PaperColor = new(1f, 0.2f, 0.08f);
    private static readonly Vector3 ShopColor = new(1f, 0.85f, 0.65f);

    // Down, and a little further over the road.
    private static readonly Vector3 LampDirection = Vector3.Normalize(new Vector3(0f, -1f, 0.25f));
    private static readonly float LampOuterCosine = MathF.Cos(float.DegreesToRadians(68f));
    private static readonly float LampInnerCosine = MathF.Cos(float.DegreesToRadians(20f));

    // Large surfaces shine nearly everywhere in front of them.
    private static readonly Vector3 SurfaceDirection = Vector3.Normalize(new Vector3(0f, -0.6f, 1f));
    private static readonly float SurfaceOuterCosine = MathF.Cos(float.DegreesToRadians(88f));
    private static readonly float SurfaceInnerCosine = MathF.Cos(float.DegreesToRadians(30f));

    /// <summary>The middle of the lamp relative to the center of a lantern.</summary>
    public static readonly Vector3 LanternOffset = new(0f, 2.5f, 1.4f);

    /// <summary>The middle of the lamp relative to the center of a street lamp.</summary>
    public static readonly Vector3 StreetLampOffset = new(0f, 3.8f, 2.2f);

    /// <summary>The middle of the lamp relative to the center of a lamp in the harbor.</summary>
    public static readonly Vector3 HarborLampOffset = new(0f, 5.2f, 1.1f);

    /// <summary>The place below a lamp in a tunnel, relative to its center.</summary>
    private static readonly Vector3 TunnelLampOffset = new(0f, -0.2f, 0f);

    /// <returns>The middle of the lamp relative to the center of the object, or null if it does not shine.</returns>
    public static Vector3? GetLampOffset(RoadsideKind kind) => kind switch
    {
        RoadsideKind.Lantern or RoadsideKind.CityLantern => LanternOffset,
        RoadsideKind.StreetLamp => StreetLampOffset,
        RoadsideKind.HarborLamp => HarborLampOffset,
        RoadsideKind.TunnelLamp => TunnelLampOffset,
        _ => null
    };

    /// <param name="origin">The origin of the results.</param>
    /// <param name="objects">What stands beside the roads.</param>
    /// <param name="buildings">The buildings with their shops and signs.</param>
    /// <param name="settings">How bright the lamps are.</param>
    /// <param name="lampObjects">Receives the index of the object that belongs to each of the first lamps.</param>
    public static SpotLight[] Create(
        WorldPosition origin,
        ReadOnlySpan<StandingObject> objects,
        ReadOnlySpan<Building> buildings,
        AtmosphereSettings settings,
        List<int> lampObjects)
    {
        var result = new List<SpotLight>();
        lampObjects.Clear();

        for (var i = 0; i < objects.Length; i++)
        {
            ref readonly var item = ref objects[i];

            if (GetLampOffset(item.Kind) is { } offset)
            {
                lampObjects.Add(i);
                result.Add(new SpotLight(
                    item.Pose.Position - origin + Vector3.Transform(offset, item.Pose.Orientation),
                    Vector3.Transform(LampDirection, item.Pose.Orientation),
                    GetLampColor(item.Kind, settings),
                    settings.LanternRange,
                    LampOuterCosine,
                    LampInnerCosine));
            }
        }

        Span<BuildingSign> signs = stackalloc BuildingSign[BuildingSign.MaxCount];

        foreach (ref readonly var building in buildings)
        {
            if (LandmarkLights.TryAdd(building, origin, settings, result))
            {
                continue;
            }

            if (building.Kind == BuildingKind.Lanterns)
            {
                result.Add(new SpotLight(
                    building.Position - origin + new Vector3(0f, building.Height - 1f, 0f),
                    -Vector3.UnitY,
                    PaperColor * (settings.CityLampBrightness * PaperStrength),
                    PaperRange,
                    LampOuterCosine,
                    LampInnerCosine));
            }
            else if (building.Clearance > 0f)
            {
                // A lamp at the ceiling of a passage.
                result.Add(new SpotLight(
                    building.Position - origin + new Vector3(0f, building.Clearance - 0.2f, 0f),
                    -Vector3.UnitY,
                    LanternColor * (settings.CityLampBrightness * PassageStrength),
                    PassageRange,
                    LampOuterCosine,
                    LampInnerCosine));
            }
            else if (building.Kind is BuildingKind.Tower or BuildingKind.Hotel or BuildingKind.ShopHouse)
            {
                AddSurface(
                    building,
                    new Vector3(0f, 2.8f, building.HalfDepth + 0.5f),
                    ShopColor * (settings.CityLampBrightness * ShopStrength),
                    ShopRange);
            }

            foreach (ref readonly var sign in signs[..BuildingSign.Create(building, signs)])
            {
                // In front of the sign, otherwise it would only shine on one side.
                AddSurface(
                    building,
                    sign.Center with { Z = building.HalfDepth + 1.8f },
                    sign.Color * (settings.CityLampBrightness * SignStrength),
                    SignRange);

                if (building.Kind == BuildingKind.ShopHouse)
                {
                    // The other signs of a house hang close to the first one.
                    break;
                }
            }
        }

        return [.. result];

        void AddSurface(in Building building, Vector3 place, Vector3 color, float range) => result.Add(new SpotLight(
            building.Position - origin + Rotate(building, place),
            Rotate(building, SurfaceDirection),
            color,
            range,
            SurfaceOuterCosine,
            SurfaceInnerCosine));
    }

    private static Vector3 GetLampColor(RoadsideKind kind, AtmosphereSettings settings) => kind switch
    {
        RoadsideKind.Lantern or RoadsideKind.CityLantern or RoadsideKind.TunnelLamp =>
            LanternColor * settings.LanternBrightness,
        RoadsideKind.HarborLamp => HarborLampColor * (settings.CityLampBrightness * HarborLampStrength),
        _ => StreetLampColor * settings.CityLampBrightness
    };

    /// <param name="world">Knows what was knocked over.</param>
    /// <param name="lampObjects">The indices of the objects that belong to the first lamps.</param>
    /// <param name="brokenLamps">Receives one bit for each of these lamps, which is set if the lamp is off.</param>
    public static void FindBroken(GameWorld world, List<int> lampObjects, uint[] brokenLamps)
    {
        Array.Clear(brokenLamps);

        for (var i = 0; i < lampObjects.Count; i++)
        {
            if (world.IsKnockedOver(lampObjects[i]))
            {
                brokenLamps[i / 32] |= 1u << (i % 32);
            }
        }
    }

    private static Vector3 Rotate(in Building building, Vector3 vector) =>
        building.Side * vector.X + building.Front * vector.Z + new Vector3(0f, vector.Y, 0f);
}
