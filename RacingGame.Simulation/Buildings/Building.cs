using System.Numerics;

namespace RacingGame.Simulation.Buildings;

/// <summary>
/// A box that cannot be moved. Its back can be shorter than its front. How it looks follows from its kind and its seed.
/// </summary>
/// <param name="Kind">What it is.</param>
/// <param name="Position">The center of its floor, at the height of the ground in front of it.</param>
/// <param name="Front">The level and normalized direction from the center to the front.</param>
/// <param name="HalfWidth">Half of the length of the front in meters.</param>
/// <param name="HalfDepth">Half of the distance between front and back in meters.</param>
/// <param name="Height">The height above the floor in meters.</param>
/// <param name="Foundation">How far the walls continue below the floor in meters, for uneven ground.</param>
/// <param name="Seed">A random number that makes similar buildings look different.</param>
public readonly record struct Building(
    BuildingKind Kind,
    WorldPosition Position,
    Vector3 Front,
    float HalfWidth,
    float HalfDepth,
    float Height,
    float Foundation,
    uint Seed)
{
    /// <summary>
    /// How much shorter half of the back is than half of the front in meters, so that rows fit around corners.
    /// </summary>
    public float Taper { get; init; }

    /// <summary>
    /// How high above the floor the building begins in meters. Cars fit below it. 0 if it stands on the ground.
    /// </summary>
    public float Clearance { get; init; }

    /// <summary>The direction along the front, to the right when looking at it.</summary>
    public Vector3 Side => new(Front.Z, 0f, -Front.X);

    /// <returns>True if a place is above or below the plan of the building.</returns>
    public bool Contains(WorldPosition place)
    {
        var offset = place - Position;
        var ahead = Vector3.Dot(offset, Front) / HalfDepth;

        return MathF.Abs(ahead) < 1f &&
               MathF.Abs(Vector3.Dot(offset, Side)) < HalfWidth - Taper * (1f - ahead) / 2f;
    }

    /// <param name="along">From -1 to 1 along <see cref="Side"/>.</param>
    /// <param name="ahead">From -1 at the back to 1 at the front.</param>
    /// <returns>The offset from <see cref="Position"/>.</returns>
    public Vector3 GetOffset(float along, float ahead) =>
        Side * (along * (HalfWidth - Taper * (1f - ahead) / 2f)) + Front * (ahead * HalfDepth);
}
