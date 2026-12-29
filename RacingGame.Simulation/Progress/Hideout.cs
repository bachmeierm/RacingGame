using System.Numerics;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Progress;

/// <summary>The place on a street where the player saves their respect and money.</summary>
public sealed class Hideout
{
    /// <summary>Half of the length of the place along the street in meters.</summary>
    public const float HalfLength = 5f;

    /// <summary>Half of its width in meters.</summary>
    public const float HalfWidth = 2f;

    private const float MaxHeight = 3f;

    // Whoever is slower than this in m/s has stopped.
    private const float StopSpeed = 1f;

    /// <param name="map">The streets.</param>
    /// <param name="settings">The place, which moves to the right side of the closest street.</param>
    /// <exception cref="ArgumentException">There is no street close to the place.</exception>
    public Hideout(RoadMap map, ProgressSettings settings)
    {
        var place = map.Find(new WorldPosition(settings.HideoutX, 0, settings.HideoutZ), Vector3.UnitX);

        if (!map.IsStreet(place.Way))
        {
            throw new ArgumentException("The hideout has to be in the city.", nameof(settings));
        }

        var sample = map.Ways[place.Way].GetSample(place.Sample);
        var ground = sample.GetPose(0f);
        Pose = ground with { Position = ground.Position + sample.Right * (sample.Width / 2f - HalfWidth) };
    }

    /// <summary>The middle of the place on the ground, facing along the street.</summary>
    public Pose Pose { get; }

    /// <summary>Where a car starts that leaves the hideout.</summary>
    public Pose StartPose => Pose with { Position = Pose.Position + Vector3.UnitY * Vehicle.RecoveryHeight };

    public bool Contains(WorldPosition position)
    {
        var place = Vector3.Transform(position - Pose.Position, Quaternion.Conjugate(Pose.Orientation));

        return MathF.Abs(place.X) < HalfWidth && MathF.Abs(place.Z) < HalfLength && MathF.Abs(place.Y) < MaxHeight;
    }

    /// <returns>True if the vehicle stands in the hideout.</returns>
    public bool IsVisitedBy(Vehicle vehicle) =>
        vehicle.Body.LinearVelocity.Length() < StopSpeed && Contains(vehicle.Body.Pose.Position);
}
