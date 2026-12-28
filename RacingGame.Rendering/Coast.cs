namespace RacingGame.Rendering;

/// <summary>The sea at height 0 and a city on its northern shore, far away from the player.</summary>
/// <param name="CityX">The position of the middle of the city in the world.</param>
/// <param name="CityZ">The position of the middle of the city in the world.</param>
/// <param name="Lights">The lights of the city, all of them north of <see cref="ShoreDistance"/>.</param>
public sealed record Coast(double CityX, double CityZ, CityLight[] Lights)
{
    /// <summary>The distance in meters from the middle of the city south to the sea.</summary>
    /// <remarks>Must match Sea.hlsl.</remarks>
    public const float ShoreDistance = 1800f;
}
