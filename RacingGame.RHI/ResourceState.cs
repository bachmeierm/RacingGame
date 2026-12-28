namespace RacingGame.RHI;

public enum ResourceState
{
    /// <summary>The previous contents are discarded. Only valid as the state before a transition.</summary>
    Undefined,
    ColorTarget,
    DepthTarget,

    /// <summary>All shaders can sample the texture.</summary>
    ShaderRead,

    /// <summary>Compute shaders can write to the volume and read it back.</summary>
    ShaderWrite,
    Present
}
