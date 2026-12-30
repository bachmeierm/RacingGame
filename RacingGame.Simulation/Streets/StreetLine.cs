using System.Text.Json.Serialization;

namespace RacingGame.Simulation.Streets;

/// <summary>A street between two junctions.</summary>
/// <param name="Start">The index of the first junction.</param>
/// <param name="End">The index of the second junction.</param>
/// <param name="Width">The width of all lanes in meters.</param>
/// <param name="SidewalkWidth">The width of the sidewalk on each side in meters.</param>
/// <param name="Points">Where the street passes between the junctions. Empty for a straight one.</param>
/// <param name="Name">What the sign says. Streets that continue each other share it.</param>
public sealed record StreetLine(
    int Start, int End, float Width, float SidewalkWidth, StreetPoint[] Points, string Name = "")
{
    /// <summary>A narrow way behind a wooden gate that saves time in a race. Civilians do not know it.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool IsShortcut { get; init; }
}
