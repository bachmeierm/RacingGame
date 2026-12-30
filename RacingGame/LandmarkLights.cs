using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Buildings;

namespace RacingGame;

/// <summary>Creates the lamps that shine at landmarks and those that belong to them.</summary>
internal static class LandmarkLights
{
    private static readonly Vector3 Warm = new(1f, 0.68f, 0.36f);
    private static readonly Vector3 Cold = new(0.7f, 0.9f, 1f);
    private static readonly Vector3 White = new(0.95f, 0.95f, 1f);
    private static readonly Vector3 Red = new(1f, 0.18f, 0.07f);
    private static readonly Vector3 Pink = new(1f, 0.1f, 0.45f);
    private static readonly Vector3 Cyan = new(0.1f, 0.65f, 1f);

    private static readonly float OuterCosine = MathF.Cos(float.DegreesToRadians(62f));
    private static readonly float InnerCosine = MathF.Cos(float.DegreesToRadians(25f));

    /// <param name="building">Any building.</param>
    /// <param name="origin">The origin of the lamps.</param>
    /// <param name="settings">How bright the lamps of the city are.</param>
    /// <param name="lamps">Receives the lamps.</param>
    /// <returns>False if the building is not a landmark.</returns>
    public static bool TryAdd(
        Building building, WorldPosition origin, AtmosphereSettings settings, List<SpotLight> lamps)
    {
        var (width, depth) = (building.HalfWidth, building.HalfDepth);

        switch (building.Kind)
        {
            case BuildingKind.NeonTower:
                foreach (var side in (ReadOnlySpan<float>)[-1f, 1f])
                {
                    Add(new(side * (width + 3f), 14f, 0f), new(side * 0.6f, -1f, 0f), Pink, 45f, strength: 2.5f);
                    Add(new(0f, 14f, side * (depth + 3f)), new(0f, -1f, side * 0.6f), Cyan, 45f, strength: 2.5f);
                }

                return true;

            case BuildingKind.Cathedral:
                foreach (var side in (ReadOnlySpan<float>)[-1f, 1f])
                {
                    Add(new(side * 14f, 0.5f, depth + 14f), new(side * 0.1f, 1f, -0.7f), Warm, 60f, strength: 1.3f);
                    Add(new(side * 34f, 0.5f, 8f), new(-side, 0.7f, -0.1f), Warm, 45f, strength: 1f);
                    Add(new(side * 34f, 0.5f, -16f), new(-side, 0.8f, 0f), Warm, 45f, strength: 1f);
                }

                return true;

            case BuildingKind.BellTower:
                foreach (var side in (ReadOnlySpan<float>)[-1f, 1f])
                {
                    Add(new(side * 13f, 0.5f, side * 2f), new(-side * 0.35f, 1f, 0f), Warm, 60f, strength: 3f);
                    Add(new(side * 2f, 0.5f, side * 13f), new(0f, 1f, -side * 0.35f), Warm, 60f, strength: 3f);
                }

                return true;

            case BuildingKind.Pagoda:
                foreach (var side in (ReadOnlySpan<float>)[-1f, 1f])
                {
                    Add(new(side * 15f, 0.5f, side * 3f), new(-side * 0.4f, 1f, 0f), Red, 60f, strength: 3f);
                    Add(new(side * 3f, 0.5f, side * 15f), new(0f, 1f, -side * 0.4f), Red, 60f, strength: 3f);
                }

                return true;

            case BuildingKind.FerrisWheel:
                Add(new(0f, 12f, 6f), new(0f, -1f, 0.4f), Pink, 40f, strength: 2f);
                Add(new(0f, 12f, -6f), new(0f, -1f, -0.4f), Cyan, 40f, strength: 2f);
                return true;

            case BuildingKind.GantryCrane:
                Add(new(0f, 31f, 0f), -Vector3.UnitY, Cold, 55f, strength: 4f);
                Add(new(0f, 31f, 34f), -Vector3.UnitY, Cold, 55f, strength: 4f);
                return true;

            case BuildingKind.Mansion:
                Add(new(0f, building.Height + 9f, depth), new(0f, -1f, -0.5f), Warm, 30f, strength: 1.5f);
                Add(new(-width, building.Height + 6f, depth + 6f), new(0.6f, -0.5f, -0.6f), Warm, 40f, strength: 1.5f);
                return true;

            case BuildingKind.Workshop:
                foreach (var side in (ReadOnlySpan<float>)[-1f, 1f])
                {
                    Add(new(side * 2.6f, 4.5f, 3.2f), -Vector3.UnitY, White, 13f, strength: 0.5f);
                    Add(new(side * 2.6f, 4.5f, -3.2f), -Vector3.UnitY, White, 13f, strength: 0.5f);
                    Add(new(side * 1.6f, 4.6f, depth + 0.4f), new(0f, -1f, 0.7f), White, 20f, strength: 0.45f);
                }

                Add(new(-width + 0.8f, 3.7f, 0f), new(1f, -0.5f, 0f), Pink, 14f, strength: 0.8f);
                Add(new(width - 0.8f, 3.7f, 0f), new(-1f, -0.5f, 0f), Cyan, 14f, strength: 0.8f);
                Add(new(0f, 8f, depth + 1.5f), new(0f, -1f, 0.8f), Pink, 28f, strength: 0.9f);
                return true;

            case BuildingKind.LandmarkPart:
                return true;

            default:
                return false;
        }

        void Add(Vector3 place, Vector3 direction, Vector3 color, float range, float strength) =>
            lamps.Add(new SpotLight(
                building.Position - origin + Rotate(place),
                Vector3.Normalize(Rotate(direction)),
                color * (settings.CityLampBrightness * strength),
                range,
                OuterCosine,
                InnerCosine));

        Vector3 Rotate(Vector3 vector) =>
            building.Side * vector.X + building.Front * vector.Z + new Vector3(0f, vector.Y, 0f);
    }
}
