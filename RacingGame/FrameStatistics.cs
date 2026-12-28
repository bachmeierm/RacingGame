namespace RacingGame;

/// <param name="AllocatedBytes">The managed memory that the last frame allocated, without the debug overlay.</param>
/// <param name="SceneTime">The time that the GPU needed for the scene in milliseconds.</param>
/// <param name="UserInterfaceTime">The time that the GPU needed for the user interface in milliseconds.</param>
internal readonly record struct FrameStatistics(long AllocatedBytes, float SceneTime, float UserInterfaceTime);
