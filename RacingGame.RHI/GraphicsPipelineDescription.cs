namespace RacingGame.RHI;

/// <summary>
/// A pipeline that draws triangles. Counterclockwise triangles face the viewer, the others are culled.
/// </summary>
/// <param name="VertexShader">A shader with the entry point <c>VertexMain</c>.</param>
/// <param name="FragmentShader">A shader with the entry point <c>FragmentMain</c>.</param>
/// <param name="ColorFormat">The format of the render target.</param>
public readonly record struct GraphicsPipelineDescription(
    ShaderHandle VertexShader,
    ShaderHandle FragmentShader,
    PixelFormat ColorFormat);
