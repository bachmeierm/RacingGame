using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>Creates pipelines from the shaders that Shaders.targets embeds into this assembly.</summary>
internal static class ShaderLibrary
{
    /// <param name="device">Creates the pipeline.</param>
    /// <param name="shaderName">The name of the .hlsl file without its extension.</param>
    /// <param name="description">The remaining settings. Its shaders are replaced.</param>
    /// <returns>A pipeline without a fragment shader if there is no color format.</returns>
    public static PipelineHandle CreateGraphicsPipeline(
        GraphicsDevice device,
        string shaderName,
        in GraphicsPipelineDescription description)
    {
        var vertexShader = CreateShader(device, $"{shaderName}.vertex.spv");
        ShaderHandle fragmentShader = default;

        if (description.ColorFormat.HasValue)
        {
            fragmentShader = CreateShader(device, $"{shaderName}.fragment.spv");
        }

        var pipeline = device.CreateGraphicsPipeline(
            description with { VertexShader = vertexShader, FragmentShader = fragmentShader }, shaderName);

        device.Destroy(vertexShader);

        if (fragmentShader != default)
        {
            device.Destroy(fragmentShader);
        }

        return pipeline;
    }

    /// <param name="device">Creates the pipeline.</param>
    /// <param name="shaderName">The name of the .hlsl file without its extension.</param>
    public static PipelineHandle CreateComputePipeline(GraphicsDevice device, string shaderName)
    {
        var shader = CreateShader(device, $"{shaderName}.compute.spv");
        var pipeline = device.CreateComputePipeline(shader, shaderName);
        device.Destroy(shader);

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
