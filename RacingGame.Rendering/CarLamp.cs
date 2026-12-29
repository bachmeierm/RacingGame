namespace RacingGame.Rendering;

/// <summary>The lamp of a car that a part belongs to.</summary>
/// <remarks>Must match Car.hlsli.</remarks>
public enum CarLamp : uint
{
    None,
    Headlamp,
    Taillamp,

    /// <summary>A display in the cabin.</summary>
    Display
}
