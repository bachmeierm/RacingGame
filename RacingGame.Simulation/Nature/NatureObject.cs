namespace RacingGame.Simulation.Nature;

/// <summary>A plant or a rock, as it is stored. Its height follows from the terrain.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="X">The position in meters.</param>
/// <param name="Z">The position in meters.</param>
/// <param name="Yaw">The rotation around the vertical axis in radians.</param>
/// <param name="Scale">The size compared to an average one of its kind.</param>
public readonly record struct NatureObject(NatureKind Kind, float X, float Z, float Yaw, float Scale)
{
    public const float MinScale = 0.1f;
    public const float MaxScale = 5f;
}
