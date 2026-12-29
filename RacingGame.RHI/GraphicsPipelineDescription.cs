namespace RacingGame.RHI;

/// <summary>Describes a pipeline that draws triangles.</summary>
/// <param name="VertexShader">A shader with the entry point <c>VertexMain</c>.</param>
/// <param name="FragmentShader">
/// A shader with the entry point <c>FragmentMain</c>. Not used if only depth is written.
/// </param>
/// <param name="ColorFormat">The format of the color attachment, or null to draw only depth.</param>
public readonly record struct GraphicsPipelineDescription(
    ShaderHandle VertexShader,
    ShaderHandle FragmentShader,
    PixelFormat? ColorFormat)
{
    /// <summary>
    /// Tests depth and also writes it, except when blending. Must match whether rendering has a depth target. The same
    /// depth again passes the test.
    /// </summary>
    public bool UsesDepth { get; init; }

    /// <summary>
    /// Leaves the color attachment as it is, so that a second pipeline only has to draw the visible surfaces.
    /// </summary>
    public bool KeepsColor { get; init; }

    /// <summary>Whether the <see cref="FragmentShader"/> is used.</summary>
    public bool HasFragmentShader => ColorFormat.HasValue && !KeepsColor;

    /// <summary>Blends with the existing color by the alpha of the fragment instead of replacing it.</summary>
    public bool UsesAlphaBlending { get; init; }

    /// <summary>Must match the render targets.</summary>
    public SampleCount SampleCount { get; init; }

    /// <summary>Also draws triangles that face away, which are the clockwise ones.</summary>
    public bool IsDoubleSided { get; init; }
}
