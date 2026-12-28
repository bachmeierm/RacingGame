using System.Numerics;
using RacingGame.RHI;

namespace RacingGame.Rendering;

public sealed class Renderer : IDisposable
{
    private static readonly Vector4 NightSky = new(0.005f, 0.008f, 0.02f, 1f);

    private readonly GraphicsDevice device;
    private readonly Swapchain swapchain;
    private readonly PipelineHandle trianglePipeline;
    private readonly BufferHandle triangleVertices;
    private readonly TextureHandle checkerboard;
    private readonly SamplerHandle sampler;

    public Renderer(GraphicsDevice device, uint width, uint height)
    {
        this.device = device;
        swapchain = device.CreateSwapchain(width, height);
        trianglePipeline = ShaderLibrary.CreateGraphicsPipeline(device, "Triangle", swapchain.Format);

        triangleVertices = device.CreateBuffer<Vertex>(
            [
                new Vertex(new Vector2(-0.6f, -0.5f), new Vector2(0f, 4f)),
                new Vertex(new Vector2(0.6f, -0.5f), new Vector2(4f, 4f)),
                new Vertex(new Vector2(0f, 0.6f), new Vector2(2f, 0f))
            ],
            "Triangle vertices");

        checkerboard = device.CreateTexture(
            new TextureDescription(Width: 2, Height: 2, PixelFormat.Rgba8Srgb),
            [
                255, 60, 160, 255, 40, 200, 255, 255,
                40, 200, 255, 255, 255, 60, 160, 255
            ],
            "Checkerboard");

        sampler = device.CreateSampler(
            new SamplerDescription(TextureFilter.Nearest, TextureAddressMode.Repeat), "Nearest repeat");
    }

    /// <param name="width">The current width of the window in pixels.</param>
    /// <param name="height">The current height of the window in pixels.</param>
    /// <returns>False if nothing could be drawn, because the window is minimized or changed its size.</returns>
    public bool Render(uint width, uint height)
    {
        if (width != swapchain.Width || height != swapchain.Height)
        {
            swapchain.Resize(width, height);
        }

        if (!device.TryBeginFrame(swapchain, out var frame))
        {
            swapchain.Resize(width, height);
            return false;
        }

        var commands = frame.Commands;

        commands.Transition(frame.BackBuffer, ResourceState.Undefined, ResourceState.ColorTarget);
        commands.BeginRendering(new ColorAttachment(frame.BackBuffer, NightSky));
        DrawTriangle(commands);
        commands.EndRendering();
        commands.Transition(frame.BackBuffer, ResourceState.ColorTarget, ResourceState.Present);

        device.EndFrame();

        return true;
    }

    public void Dispose()
    {
        device.Destroy(sampler);
        device.Destroy(checkerboard);
        device.Destroy(triangleVertices);
        device.Destroy(trianglePipeline);
        swapchain.Dispose();
    }

    private void DrawTriangle(CommandList commands)
    {
        var view = device.AllocateFrameData<ViewData>(1);

        // Keeps the proportions of the triangle for every window size.
        view.Elements[0] = new ViewData(new Vector2((float)swapchain.Height / swapchain.Width, 1f));

        commands.BindPipeline(trianglePipeline);
        commands.SetConstants(new TriangleConstants(
            triangleVertices.Index,
            view.Buffer.Index,
            view.FirstElement,
            checkerboard.Index,
            sampler.Index));
        commands.Draw(vertexCount: 3);
    }

    // The structs must match Triangle.hlsl.

    private readonly record struct Vertex(Vector2 Position, Vector2 TextureCoordinate);

    private readonly record struct ViewData(Vector2 Scale);

    private readonly record struct TriangleConstants(
        uint VertexBuffer,
        uint ViewBuffer,
        uint ViewIndex,
        uint Texture,
        uint Sampler);
}
