using System.Numerics;
using RacingGame.Simulation.Streets;

namespace RacingGame.Simulation.Buildings;

/// <summary>
/// The solid boxes of landmarks. The first one also stands for everything that is visible, the others only stop cars.
/// </summary>
internal static class LandmarkLots
{
    /// <param name="landmark">The landmark.</param>
    /// <param name="center">Its place relative to the origin of the streets.</param>
    public static Lot[] Create(in Landmark landmark, Vector2 center)
    {
        var (sine, cosine) = MathF.SinCos(float.DegreesToRadians(landmark.YawDegrees));
        var front = new Vector2(sine, cosine);

        switch (landmark.Kind)
        {
            case LandmarkKind.NeonTower:
                return [CreateMain(BuildingKind.NeonTower, halfWidth: 15f, halfDepth: 15f, height: 134f)];

            case LandmarkKind.Cathedral:
                return
                [
                    CreateMain(BuildingKind.Cathedral, halfWidth: 11f, halfDepth: 26f, height: 21f),
                    CreatePart(along: -16f, ahead: 21f, halfWidth: 5f, halfDepth: 5f, height: 44f),
                    CreatePart(along: 16f, ahead: 21f, halfWidth: 5f, halfDepth: 5f, height: 44f),
                    CreatePart(along: -16f, ahead: -9f, halfWidth: 5f, halfDepth: 8f, height: 21f),
                    CreatePart(along: 16f, ahead: -9f, halfWidth: 5f, halfDepth: 8f, height: 21f)
                ];

            case LandmarkKind.FerrisWheel:
                return
                [
                    CreateMain(BuildingKind.FerrisWheel, halfWidth: 7f, halfDepth: 4f, height: 1.2f),
                    CreatePart(along: -14f, ahead: -6f, halfWidth: 0.8f, halfDepth: 0.8f, height: 6f),
                    CreatePart(along: 14f, ahead: -6f, halfWidth: 0.8f, halfDepth: 0.8f, height: 6f),
                    CreatePart(along: -14f, ahead: 6f, halfWidth: 0.8f, halfDepth: 0.8f, height: 6f),
                    CreatePart(along: 14f, ahead: 6f, halfWidth: 0.8f, halfDepth: 0.8f, height: 6f)
                ];

            case LandmarkKind.GantryCrane:
                return
                [
                    // The beams between the legs.
                    CreateMain(BuildingKind.GantryCrane, halfWidth: 7.8f, halfDepth: 12.2f, height: 38f) with
                    {
                        Clearance = 33f
                    },
                    CreatePart(along: -9f, ahead: -14f, halfWidth: 1f, halfDepth: 1.6f, height: 33f),
                    CreatePart(along: 9f, ahead: -14f, halfWidth: 1f, halfDepth: 1.6f, height: 33f),
                    CreatePart(along: -9f, ahead: 14f, halfWidth: 1f, halfDepth: 1.6f, height: 33f),
                    CreatePart(along: 9f, ahead: 14f, halfWidth: 1f, halfDepth: 1.6f, height: 33f)
                ];

            case LandmarkKind.Mansion:
                return [CreateMain(BuildingKind.Mansion, halfWidth: 26f, halfDepth: 17f, height: 3f)];

            case LandmarkKind.Pagoda:
                return [CreateMain(BuildingKind.Pagoda, halfWidth: 7f, halfDepth: 7f, height: 48f)];

            case LandmarkKind.BellTower:
                return [CreateMain(BuildingKind.BellTower, halfWidth: 4f, halfDepth: 4f, height: 46f)];

            case LandmarkKind.Workshop:
                return CreateWorkshop();

            default:
                throw new ArgumentException($"{landmark.Kind} is not a kind of landmark.");
        }

        Lot CreateMain(BuildingKind kind, float halfWidth, float halfDepth, float height) =>
            new(kind, center, front, halfWidth, halfDepth, height, Seed: 0);

        // Everything around the inside. The first one is the roof.
        Lot[] CreateWorkshop()
        {
            const float gap = LotPlan.Seam / 2f;
            const float wall = Workshop.WallThickness / 2f;
            const float width = Workshop.HalfWidth;
            const float depth = Workshop.HalfDepth;
            const float inside = depth - 2f * wall;
            const float apron = (Workshop.WallThickness + Workshop.ApronLength) / 2f;
            const float pier = (width - Workshop.GateHalfWidth) / 2f;

            return
            [
                CreateMain(BuildingKind.Workshop, width, depth, Workshop.RoofHeight) with
                {
                    Clearance = Workshop.CeilingHeight
                },
                CreatePart(along: wall - width, ahead: 0f, wall, inside - gap, Workshop.CeilingHeight - gap),
                CreatePart(along: width - wall, ahead: 0f, wall, inside - gap, Workshop.CeilingHeight - gap),
                CreatePart(along: 0f, ahead: wall - depth, width, wall, Workshop.CeilingHeight - gap),
                CreatePart(along: pier - width, ahead: depth - wall, pier, wall, Workshop.CeilingHeight - gap),
                CreatePart(along: width - pier, ahead: depth - wall, pier, wall, Workshop.CeilingHeight - gap),
                CreatePart(along: 0f, ahead: depth - wall, Workshop.GateHalfWidth - gap, wall, Workshop.CeilingHeight - gap)
                    with { Clearance = Workshop.GateHeight },
                CreatePart(along: 0f, ahead: 0f, width - 2f * wall - gap, inside - gap, Workshop.FloorHeight),
                CreatePart(
                    along: 0f,
                    ahead: inside + apron,
                    Workshop.GateHalfWidth - gap,
                    apron - gap,
                    Workshop.FloorHeight)
            ];
        }

        Lot CreatePart(float along, float ahead, float halfWidth, float halfDepth, float height)
        {
            var part = CreateMain(BuildingKind.LandmarkPart, halfWidth, halfDepth, height);

            return part with { Center = center + part.Side * along + front * ahead };
        }
    }
}
