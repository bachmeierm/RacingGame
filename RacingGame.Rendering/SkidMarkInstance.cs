using System.Numerics;

namespace RacingGame.Rendering;

/// <summary>A piece of a dark mark on the ground.</summary>
/// <param name="Start">The middle of the start relative to the camera.</param>
/// <param name="StartSide">The way from there to the right edge.</param>
/// <param name="End">The middle of the end relative to the camera.</param>
/// <param name="EndSide">The way from there to the right edge.</param>
/// <param name="Normal">The normal of the ground.</param>
/// <param name="StartOpacity">How much of the ground the start covers, from 0 to 1.</param>
/// <param name="EndOpacity">How much of the ground the end covers, from 0 to 1.</param>
/// <remarks>Must match SkidMark.hlsl.</remarks>
public readonly record struct SkidMarkInstance(
    Vector3 Start,
    Vector3 StartSide,
    Vector3 End,
    Vector3 EndSide,
    Vector3 Normal,
    float StartOpacity,
    float EndOpacity);
