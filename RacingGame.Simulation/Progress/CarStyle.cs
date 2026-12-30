namespace RacingGame.Simulation.Progress;

/// <summary>How the car of the player looks. Of each part, 0 is the one from the factory.</summary>
/// <param name="Hue">The color from red over green and blue back to red, from 0 to 1.</param>
/// <param name="Saturation">From 0 (gray) to 1.</param>
/// <param name="Brightness">From 0 (black) to 1.</param>
/// <param name="IsMatte">Whether the paint has no clear coat.</param>
/// <param name="Rims">The number of the rims.</param>
/// <param name="Spoiler">The number of the spoiler.</param>
/// <param name="Hood">The number of the hood.</param>
/// <param name="Underglow">The number of the light below the car.</param>
public readonly record struct CarStyle(
    float Hue,
    float Saturation,
    float Brightness,
    bool IsMatte,
    int Rims,
    int Spoiler,
    int Hood,
    int Underglow)
{
    /// <summary>The car at the start of the game.</summary>
    public static readonly CarStyle Stock = new(0.6f, 0.85f, 0.75f, IsMatte: false, 0, 0, 0, 0);

    public int Get(StylePart part) => part switch
    {
        StylePart.Rims => Rims,
        StylePart.Spoiler => Spoiler,
        StylePart.Hood => Hood,
        StylePart.Underglow => Underglow,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, message: null)
    };

    /// <returns>The same car with another part.</returns>
    public CarStyle With(StylePart part, int number) => part switch
    {
        StylePart.Rims => this with { Rims = number },
        StylePart.Spoiler => this with { Spoiler = number },
        StylePart.Hood => this with { Hood = number },
        StylePart.Underglow => this with { Underglow = number },
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, message: null)
    };

    /// <returns>The same car with the paint of another one.</returns>
    public CarStyle WithPaintOf(in CarStyle other) => this with
    {
        Hue = other.Hue, Saturation = other.Saturation, Brightness = other.Brightness, IsMatte = other.IsMatte
    };
}
