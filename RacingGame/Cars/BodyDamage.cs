using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Cars;

/// <summary>
/// Remembers where the cars were hit, so that their bodies show it. It has no influence on the simulation.
/// </summary>
internal sealed class BodyDamage
{
    // Weaker parts of an impact are only scraping, in m/s of the change of speed within one step.
    private const float MinImpact = 0.35f;

    // A wall at 100 km/h pushes the metal in by about 0.35 m.
    private const float DepthPerSpeed = 0.013f;
    private const float MaxDepth = 0.4f;

    // Closer impacts deepen the same dent, in meters.
    private const float MergeDistance = 0.7f;

    // Whoever moves further within one step was put somewhere else, in meters.
    private const float MaxJump = 2f;

    // Below this part of the vertical direction, only the underbody was hit.
    private const float MaxUpwardNormal = 0.7f;

    private readonly CarDent[] dents;
    private readonly WorldPosition[] previousPositions;
    private readonly Vector3[] previousVelocities;

    public BodyDamage(int vehicleCount)
    {
        dents = new CarDent[vehicleCount * CarDents.Count];
        previousPositions = new WorldPosition[vehicleCount];
        previousVelocities = new Vector3[vehicleCount];
    }

    /// <param name="vehicle">The index of the vehicle in the world.</param>
    public CarDents this[int vehicle]
    {
        get
        {
            var own = GetDents(vehicle);

            return new CarDents(own[0], own[1], own[2], own[3]);
        }
    }

    /// <summary>Must be called after every step of the world.</summary>
    /// <param name="vehicles">All vehicles of the world.</param>
    public void Step(ReadOnlySpan<Vehicle> vehicles)
    {
        for (var i = 0; i < vehicles.Length; i++)
        {
            var vehicle = vehicles[i];
            var body = vehicle.Body;
            var velocityChange = body.LinearVelocity - previousVelocities[i];
            var isNew = !vehicle.IsActive || (body.Pose.Position - previousPositions[i]).Length() > MaxJump;
            previousPositions[i] = body.Pose.Position;
            previousVelocities[i] = body.LinearVelocity;

            if (isNew)
            {
                // Somebody who appears at another place is a new car, but the player keeps theirs until it is repaired.
                if (i != GameScene.PlayerIndex)
                {
                    Repair(i);
                }
            }
            else if (vehicle.TryGetHardestContact(out var contact))
            {
                // Not the impulse of the contact, because several of them share an impact.
                Add(GetDents(i), body.Pose, contact, impact: Vector3.Dot(velocityChange, contact.Normal));
            }
        }
    }

    /// <param name="vehicle">The index of the vehicle in the world.</param>
    public void Repair(int vehicle) => GetDents(vehicle).Clear();

    private static void Add(Span<CarDent> dents, in Pose pose, in SurfaceContact contact, float impact)
    {
        var toBody = Quaternion.Conjugate(pose.Orientation);
        var normal = Vector3.Transform(contact.Normal, toBody);

        if (impact < MinImpact || normal.Y > MaxUpwardNormal)
        {
            return;
        }

        var place = Vector3.Transform(contact.Position - pose.Position, toBody);
        ref var dent = ref Choose(dents, place);

        if (dent.Push == Vector3.Zero)
        {
            dent = new CarDent(place, Vector3.Zero);
        }

        var push = dent.Push + normal * (impact * DepthPerSpeed);
        var depth = push.Length();
        dent = dent with { Push = depth > MaxDepth ? push * (MaxDepth / depth) : push };
    }

    /// <returns>A dent near the place, otherwise an unused one, otherwise the closest one.</returns>
    private static ref CarDent Choose(Span<CarDent> dents, Vector3 place)
    {
        var closest = 0;
        var closestDistance = float.PositiveInfinity;
        var unused = -1;

        for (var i = 0; i < dents.Length; i++)
        {
            if (dents[i].Push == Vector3.Zero)
            {
                unused = i;
                continue;
            }

            var distance = Vector3.Distance(dents[i].Position, place);

            if (distance < closestDistance)
            {
                closest = i;
                closestDistance = distance;
            }
        }

        return ref dents[closestDistance > MergeDistance && unused >= 0 ? unused : closest];
    }

    private Span<CarDent> GetDents(int vehicle) => dents.AsSpan(vehicle * CarDents.Count, CarDents.Count);
}
