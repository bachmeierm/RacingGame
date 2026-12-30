namespace RacingGame.Cars;

/// <summary>The look of a rim. Its spokes come in pairs.</summary>
/// <param name="SpokePairCount">The number of pairs.</param>
/// <param name="Spread">Half of the angle between the spokes of a pair in radians.</param>
/// <param name="HalfWidth">Half of the width of a spoke in meters.</param>
/// <param name="Depth">How much deeper the spokes begin at the hub than they end at the rim, in meters.</param>
/// <param name="Spokes">What spokes and hub are made of.</param>
/// <param name="Lip">What the edge is made of.</param>
internal sealed record RimDesign(
    int SpokePairCount, float Spread, float HalfWidth, float Depth, CarMaterial Spokes, CarMaterial Lip)
{
    public static readonly RimDesign Stock = new(5, 0.17f, 0.013f, 0.025f, CarMaterial.Metal, CarMaterial.Metal);
}
