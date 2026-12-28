using System.Numerics;
using ImGuiNET;
using RacingGame.RHI;

namespace RacingGame.Rendering;

public sealed class Renderer : IDisposable
{
    // Must match NightSkyColor in Lighting.hlsli.
    private static readonly Vector4 NightSky = new(0.005f, 0.008f, 0.02f, 1f);

    private readonly GraphicsDevice device;
    private readonly Swapchain swapchain;
    private readonly GroundRenderer groundRenderer;
    private readonly BoxRenderer boxRenderer;
    private readonly ImGuiRenderer imGuiRenderer;

    private TextureHandle depthTarget;
    private (uint Width, uint Height) depthTargetSize;

    /// <param name="device">Draws everything. Must outlive the renderer.</param>
    /// <param name="width">The width of the window in pixels.</param>
    /// <param name="height">The height of the window in pixels.</param>
    /// <param name="fonts">The fonts of the ImGui context whose output is drawn.</param>
    public Renderer(GraphicsDevice device, uint width, uint height, ImFontAtlasPtr fonts)
    {
        this.device = device;
        swapchain = device.CreateSwapchain(width, height);
        groundRenderer = new GroundRenderer(device, swapchain.Format);
        boxRenderer = new BoxRenderer(device, swapchain.Format);
        imGuiRenderer = new ImGuiRenderer(device, swapchain.Format, fonts);
    }

    /// <param name="width">The current width of the window in pixels.</param>
    /// <param name="height">The current height of the window in pixels.</param>
    /// <param name="camera">The point of view.</param>
    /// <param name="boxes">The boxes to draw.</param>
    /// <param name="userInterface">The output of ImGui, or default to draw none.</param>
    /// <returns>False if nothing could be drawn, because the window is minimized or changed its size.</returns>
    public bool Render(
        uint width,
        uint height,
        in CameraView camera,
        ReadOnlySpan<BoxInstance> boxes,
        ImDrawDataPtr userInterface)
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

        ResizeDepthTarget();

        var commands = frame.Commands;
        commands.Transition(frame.BackBuffer, ResourceState.Undefined, ResourceState.ColorTarget);
        commands.Transition(depthTarget, ResourceState.Undefined, ResourceState.DepthTarget);

        DrawScene(commands, frame.BackBuffer, camera, boxes);

        if (ImGuiRenderer.HasContent(userInterface))
        {
            // The interface is drawn on top of the finished scene without depth.
            commands.Transition(frame.BackBuffer, ResourceState.ColorTarget, ResourceState.ColorTarget);
            commands.BeginRendering(new ColorAttachment(frame.BackBuffer, ClearColor: null));
            imGuiRenderer.Draw(commands, userInterface);
            commands.EndRendering();
        }

        commands.Transition(frame.BackBuffer, ResourceState.ColorTarget, ResourceState.Present);
        device.EndFrame();

        return true;
    }

    public void Dispose()
    {
        imGuiRenderer.Dispose();
        boxRenderer.Dispose();
        groundRenderer.Dispose();

        if (depthTarget != default)
        {
            device.Destroy(depthTarget);
        }

        swapchain.Dispose();
    }

    private void DrawScene(
        CommandList commands,
        TextureHandle backBuffer,
        in CameraView camera,
        ReadOnlySpan<BoxInstance> boxes)
    {
        var aspectRatio = (float)swapchain.Width / swapchain.Height;
        var viewRotation = Matrix4x4.CreateFromQuaternion(Quaternion.Conjugate(camera.Orientation));
        var projection = Projection.CreatePerspective(camera.VerticalFieldOfView, aspectRatio);

        var view = device.AllocateFrameData<ViewConstants>(1);
        view.Elements[0] = new ViewConstants(viewRotation * projection, camera.GroundPosition);

        commands.BeginRendering(new ColorAttachment(backBuffer, NightSky), depthTarget);

        // The ground comes last, because boxes hide parts of it.
        boxRenderer.Draw(commands, view, boxes);
        groundRenderer.Draw(commands, view);

        commands.EndRendering();
    }

    private void ResizeDepthTarget()
    {
        var size = (swapchain.Width, swapchain.Height);

        if (depthTargetSize == size)
        {
            return;
        }

        if (depthTarget != default)
        {
            device.Destroy(depthTarget);
        }

        depthTarget = device.CreateDepthTarget(size.Width, size.Height, "Depth target");
        depthTargetSize = size;
    }
}
