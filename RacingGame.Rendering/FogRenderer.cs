using System.Numerics;
using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>
/// Calculates the fog in a grid of cells in front of the camera. First every cell receives its density and the light
/// that arrives there, then the cells are summed up from front to back. All surfaces read the result.
/// </summary>
internal sealed class FogRenderer(GraphicsDevice device) : IDisposable
{
    /// <summary>The distance in meters that the grid covers. A formula continues the fog behind it.</summary>
    public const float Range = 250f;

    /// <summary>The distance in meters after which the clouds of the fog repeat.</summary>
    /// <remarks>Must match Fog.hlsli.</remarks>
    private const double PatternSize = 1280.0;

    // Must match the numthreads attributes of the shaders.
    private const uint GroupSize = 8;

    // The movement of the clouds in m/s.
    private static readonly Vector3 Wind = new(1.6f, 0.15f, 0.9f);

    private readonly PipelineHandle lightPipeline = ShaderLibrary.CreateComputePipeline(device, "FogLight");
    private readonly PipelineHandle sumPipeline = ShaderLibrary.CreateComputePipeline(device, "FogSum");

    private readonly SamplerHandle sampler = device.CreateSampler(
        new SamplerDescription(TextureFilter.Linear, TextureAddressMode.ClampToEdge), "Fog");

    public uint Sampler => sampler.Index;

    /// <returns>The position of the camera among the clouds, which the wind moves.</returns>
    public static Vector3 GetPatternPosition(in CameraView camera, double time) => new(
        Wrap(camera.X - Wind.X * time), Wrap(camera.Y - Wind.Y * time), Wrap(camera.Z - Wind.Z * time));

    /// <summary>Adds the passes that calculate the fog.</summary>
    /// <param name="graph">Receives the passes.</param>
    /// <param name="shadowMaps">The maps that keep light away from the fog.</param>
    /// <param name="quality">How fine the grid is.</param>
    /// <returns>
    /// The light that the fog adds up to a distance and the share of the light behind it that is left.
    /// </returns>
    public GraphTexture AddPasses(RenderGraph graph, GraphTexture[] shadowMaps, GraphicsQuality quality)
    {
        var grid = quality.GetFogGrid();
        var description = new VolumeDescription(grid.Width, grid.Height, grid.Depth, PixelFormat.Rgba16Float);
        var light = graph.AddVolume("Fog light", description);
        var sum = graph.AddVolume("Fog sum", description);

        graph.AddPass(new GraphPass(
            RenderPass.Fog,
            ColorTarget: null,
            (CommandList commands, in FrameContent content) =>
            {
                commands.BindPipeline(lightPipeline);
                commands.SetConstants(new LightConstants(
                    content.View.Buffer, content.View.Index, graph.GetTexture(light).Index));
                commands.Dispatch(GetGroups(grid.Width), GetGroups(grid.Height), grid.Depth);
            })
        {
            VolumeTarget = light,
            Reads = shadowMaps
        });

        graph.AddPass(new GraphPass(
            RenderPass.Fog,
            ColorTarget: null,
            (CommandList commands, in FrameContent content) =>
            {
                commands.BindPipeline(sumPipeline);
                commands.SetConstants(new SumConstants(
                    graph.GetTexture(light).Index, graph.GetTexture(sum).Index, Range));
                commands.Dispatch(GetGroups(grid.Width), GetGroups(grid.Height), groupsZ: 1);
            })
        {
            VolumeTarget = sum,
            Reads = [light]
        });

        return sum;
    }

    public void Dispose()
    {
        device.Destroy(sampler);
        device.Destroy(sumPipeline);
        device.Destroy(lightPipeline);
    }

    private static uint GetGroups(uint cells) => (cells + GroupSize - 1) / GroupSize;

    private static float Wrap(double value) => (float)(value - Math.Floor(value / PatternSize) * PatternSize);

    // The structs must match FogLight.hlsl and FogSum.hlsl.

    private readonly record struct LightConstants(uint ViewBuffer, uint ViewIndex, uint Target);

    private readonly record struct SumConstants(uint Light, uint Target, float Range);
}
