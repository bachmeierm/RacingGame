using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>Creates pipelines from the shaders that Shaders.targets embeds into this assembly.</summary>
internal static class ShaderLibrary
{
    /// <param name="device">Creates the pipeline.</param>
    /// <param name="shaderName">The name of the .hlsl file without its extension.</param>
    /// <param name="description">The remaining settings. Its shaders are replaced.</param>
    public static PipelineHandle CreateGraphicsPipeline(
        GraphicsDevice device,
        string shaderName,
        in GraphicsPipelineDescription description)
    {
        var vertexShader = CreateShader(device, $"{shaderName}.vertex.spv");
        var fragmentShader = CreateShader(device, $"{shaderName}.fragment.spv");

        var pipeline = device.CreateGraphicsPipeline(
            description with { VertexShader = vertexShader, FragmentShader = fragmentShader }, shaderName);

        device.Destroy(vertexShader);
        device.Destroy(fragmentShader);

        return pipeline;
    }

    private static ShaderHandle CreateShader(GraphicsDevice device, string fileName)
    {
        using var stream = typeof(ShaderLibrary).Assembly.GetManifestResourceStream(fileName) ??
                           throw new ArgumentException($"The shader {fileName} does not exist.");

        var code = new byte[stream.Length];
        stream.ReadExactly(code);

        return device.CreateShader(code, fileName);
    }
}
