namespace RacingGame.RHI;

public enum ResourceState
{
    /// <summary>The previous contents are discarded. Only valid as the state before a transition.</summary>
    Undefined,
    ColorTarget,
    DepthTarget,

    /// <summary>Fragment shaders can sample the texture.</summary>
    ShaderRead,
    Present
}
