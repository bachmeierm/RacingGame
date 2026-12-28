using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>Creates pipelines from the shaders that Shaders.targets embeds into this assembly.</summary>
internal static class ShaderLibrary
{
    public static PipelineHandle CreateGraphicsPipeline(GraphicsDevice device, string shaderName, PixelFormat colorFormat)
    {
        var vertexShader = CreateShader(device, $"{shaderName}.vertex.spv");
        var fragmentShader = CreateShader(device, $"{shaderName}.fragment.spv");

        var pipeline = device.CreateGraphicsPipeline(
            new GraphicsPipelineDescription(vertexShader, fragmentShader, colorFormat), shaderName);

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
