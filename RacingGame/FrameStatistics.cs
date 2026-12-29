namespace RacingGame;

/// <param name="AllocatedBytes">The managed memory that the last frame allocated, without the debug overlay.</param>
/// <param name="ShadowTime">The time that the GPU needed for the shadow maps in milliseconds.</param>
/// <param name="FogTime">The time that the GPU needed to calculate the fog in milliseconds.</param>
/// <param name="ReflectionTime">
/// The time that the GPU needed for the reflections in wet streets in milliseconds.
/// </param>
/// <param name="SceneTime">The time that the GPU needed for the scene in milliseconds.</param>
/// <param name="BloomTime">The time that the GPU needed for the glow in milliseconds.</param>
/// <param name="ToneMappingTime">The time that the GPU needed for the final colors in milliseconds.</param>
/// <param name="UserInterfaceTime">The time that the GPU needed for the user interface in milliseconds.</param>
internal readonly record struct FrameStatistics(
    long AllocatedBytes,
    float ShadowTime,
    float FogTime,
    float ReflectionTime,
    float SceneTime,
    float BloomTime,
    float ToneMappingTime,
    float UserInterfaceTime);
