using RacingGame.Simulation.Progress;

namespace RacingGame.Hud;

/// <summary>What the parts for the look are called, in the order of <c>Data/styles.json</c>.</summary>
internal static class StyleNames
{
    private static readonly string[] Rims = ["SERIE", "STERN", "SPEICHE", "TIEFBETT", "TURBINE"];
    private static readonly string[] Spoilers = ["OHNE", "LIPPE", "FLÜGEL", "GT"];
    private static readonly string[] Hoods = ["SERIE", "SCHLITZE", "HUTZE", "CARBON"];
    private static readonly string[] Underglows = ["OHNE", "EISBLAU", "PINK", "GRÜN", "VIOLETT", "ORANGE"];

    public static string Get(StylePart part) => part switch
    {
        StylePart.Rims => "FELGEN",
        StylePart.Spoiler => "SPOILER",
        StylePart.Hood => "HAUBE",
        StylePart.Underglow => "NEON",
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, message: null)
    };

    public static string Get(StylePart part, int variant) => part switch
    {
        StylePart.Rims => Rims[variant],
        StylePart.Spoiler => Spoilers[variant],
        StylePart.Hood => Hoods[variant],
        StylePart.Underglow => Underglows[variant],
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, message: null)
    };
}
