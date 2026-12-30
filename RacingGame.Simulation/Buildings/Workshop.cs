using System.Numerics;
using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Buildings;

/// <summary>
/// The place of the workshop, whose inside cars can enter through a gate. All lengths are in meters. Local places have
/// their origin in the middle of the floor. X points to the right and Z to the back when looking out of the gate.
/// </summary>
public sealed class Workshop
{
    public const float HalfWidth = 8f;
    public const float HalfDepth = 8.5f;
    public const float CeilingHeight = 5f;
    public const float RoofHeight = 6.4f;
    public const float WallThickness = 0.4f;
    public const float GateHalfWidth = 3f;
    public const float GateHeight = 4f;

    /// <summary>
    /// The height of the floor above the ground, level with the sidewalk. Otherwise, the nose of a car that leaves would
    /// hit its edge.
    /// </summary>
    public const float FloorHeight = 0.24f;

    /// <summary>How far the floor continues in front of the gate, up to the sidewalk.</summary>
    public const float ApronLength = 4.9f;

    // A car is completely inside if its center is this far behind the gate.
    private const float EntryDepth = 3f;

    // The gate must not close on a car whose center is closer.
    private const float GatewayDepth = 3.2f;

    // What must stay free in front of the gate, up to the lanes.
    private const float DrivewayLength = 13f;
    private const float DrivewayMargin = 1.2f;

    private const float GateHalfThickness = 0.08f;

    private readonly Building building;
    private readonly Quaternion toLocal;

    private Workshop(in Building building)
    {
        this.building = building;
        var orientation = Quaternion.CreateFromAxisAngle(
            Vector3.UnitY, MathF.Atan2(-building.Front.X, -building.Front.Z));
        toLocal = Quaternion.Conjugate(orientation);
        Floor = new Pose(building.Position + Vector3.UnitY * FloorHeight, orientation);
    }

    /// <summary>The middle of the floor, facing the gate.</summary>
    public Pose Floor { get; }

    /// <returns>The first workshop, or null if there is none.</returns>
    public static Workshop? Find(ReadOnlySpan<Building> buildings)
    {
        foreach (ref readonly var building in buildings)
        {
            if (building.Kind == BuildingKind.Workshop)
            {
                return new Workshop(building);
            }
        }

        return null;
    }

    /// <summary>Creates the closed gate, which is solid.</summary>
    public TriangleMesh CreateGate() => BuildingCollision.Create(
    [
        building with
        {
            Kind = BuildingKind.LandmarkPart,
            Position = building.Position + building.Front * (HalfDepth - WallThickness / 2f),
            HalfWidth = GateHalfWidth,
            HalfDepth = GateHalfThickness,
            Height = GateHeight,
            Clearance = 0f
        }
    ])!;

    /// <returns>True if a car with this center is completely inside.</returns>
    public bool HasEntered(WorldPosition car)
    {
        var place = GetLocal(car);

        return IsBelowRoof(place) && MathF.Abs(place.X) < HalfWidth && place.Z is > EntryDepth - HalfDepth and < HalfDepth;
    }

    /// <returns>True if a car with this center is inside or below the gate.</returns>
    public bool IsInTheWay(WorldPosition car)
    {
        var place = GetLocal(car);

        return IsBelowRoof(place) && MathF.Abs(place.X) < HalfWidth &&
               place.Z is > -HalfDepth - GatewayDepth and < HalfDepth;
    }

    /// <returns>True if a place is between the gate and the lanes, no matter how high it is.</returns>
    public bool IsInDriveway(WorldPosition position)
    {
        var place = GetLocal(position);

        return MathF.Abs(place.X) < GateHalfWidth + DrivewayMargin &&
               place.Z is > -HalfDepth - DrivewayLength and < -HalfDepth;
    }

    private static bool IsBelowRoof(Vector3 place) => place.Y is > -1f and < RoofHeight;

    private Vector3 GetLocal(WorldPosition position) => Vector3.Transform(position - Floor.Position, toLocal);
}
