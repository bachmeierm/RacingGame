using System.Numerics;
using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>Records the draws of a pass.</summary>
internal delegate void PassDrawing(CommandList commands, in FrameContent content);

/// <summary>
/// A pass of a <see cref="RenderGraph"/> with everything it accesses. It draws to a color target, to a depth target or
/// computes a volume.
/// </summary>
/// <param name="Timing">Successive passes with the same value are measured together.</param>
/// <param name="ColorTarget">The texture to draw to, or null to draw only depth or to compute.</param>
/// <param name="Draw">Must only sample the textures in <see cref="Reads"/>.</param>
internal sealed record GraphPass(RenderPass Timing, GraphTexture? ColorTarget, PassDrawing Draw)
{
    /// <summary>The clear color in linear RGBA, or null to draw on top of what earlier passes have drawn.</summary>
    public Vector4? ClearColor { get; init; }

    /// <summary>
    /// A depth texture of the same size. It is cleared first. Its contents are lost afterwards, unless there is no
    /// color target.
    /// </summary>
    public GraphTexture? DepthTarget { get; init; }

    /// <summary>
    /// Receives the average of all samples of the color target, whose own contents are lost afterwards. Null if it has
    /// only one sample per pixel.
    /// </summary>
    public GraphTexture? ResolveTarget { get; init; }

    /// <summary>The volume that a compute shader fills completely. There must be no other target then.</summary>
    public GraphTexture? VolumeTarget { get; init; }

    /// <summary>The textures that shaders sample.</summary>
    public GraphTexture[] Reads { get; init; } = [];
}
