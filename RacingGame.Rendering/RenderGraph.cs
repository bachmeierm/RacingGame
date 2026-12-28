using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>
/// Runs the passes of a frame in a fixed order. Owns the textures between them and derives all barriers once from what
/// the passes declare.
/// </summary>
internal sealed class RenderGraph(GraphicsDevice device) : IDisposable
{
    /// <summary>The image of the window. The last pass must draw to it.</summary>
    public static readonly GraphTexture BackBuffer = new(0);

    // The back buffer has no description, because it belongs to the swapchain.
    private readonly List<TextureInfo> descriptions = [default];
    private readonly List<GraphPass> addedPasses = [];

    private GraphPass[] passes = [];
    private GraphBarrier[][] barriers = [];
    private TextureHandle[] textures = [];
    private (uint Width, uint Height) size;

    /// <param name="name">Shown in validation messages and graphics debuggers.</param>
    /// <param name="format">The format of the pixels.</param>
    /// <param name="level">How often the size of the window is halved.</param>
    /// <param name="sampleCount">With more than one sample, passes cannot read the texture.</param>
    public GraphTexture AddTexture(
        string name,
        PixelFormat format,
        int level = 0,
        SampleCount sampleCount = SampleCount.One)
    {
        descriptions.Add(new TextureInfo(name, format, level, sampleCount));

        return new GraphTexture(descriptions.Count - 1);
    }

    /// <summary>Adds a square depth texture that does not depend on the size of the window.</summary>
    /// <param name="name">Shown in validation messages and graphics debuggers.</param>
    /// <param name="size">The width and height in pixels.</param>
    public GraphTexture AddDepthTexture(string name, uint size)
    {
        descriptions.Add(new TextureInfo(name, PixelFormat.Depth32Float, Level: 0, SampleCount.One, size));

        return new GraphTexture(descriptions.Count - 1);
    }

    /// <summary>Adds a volume, which does not depend on the size of the window either.</summary>
    /// <param name="name">Shown in validation messages and graphics debuggers.</param>
    /// <param name="description">The size and format.</param>
    public GraphTexture AddVolume(string name, VolumeDescription description)
    {
        descriptions.Add(new TextureInfo(name, description.Format, Level: 0, SampleCount.One, Volume: description));

        return new GraphTexture(descriptions.Count - 1);
    }

    /// <summary>Adds a pass behind the others.</summary>
    public void AddPass(GraphPass pass) => addedPasses.Add(pass);

    /// <summary>Must be called once after everything was added.</summary>
    /// <exception cref="ArgumentException">The passes do not fit together.</exception>
    public void Compile()
    {
        if (addedPasses.Count == 0 || addedPasses[^1].ColorTarget != BackBuffer)
        {
            throw new ArgumentException("The last pass must draw to the back buffer.");
        }

        passes = [.. addedPasses];
        barriers = GraphBarrier.Plan(passes, descriptions.Count);
        textures = new TextureHandle[descriptions.Count];
    }

    /// <returns>The texture of the current frame. It changes together with the size of the window.</returns>
    public TextureHandle GetTexture(GraphTexture texture) => textures[texture.Index];

    /// <summary>Records all passes. The textures must have been created with <see cref="Resize"/>.</summary>
    /// <param name="commands">The commands of the frame.</param>
    /// <param name="backBuffer">The image of the window. It can be presented afterwards.</param>
    /// <param name="content">Passed on to the passes.</param>
    public void Execute(
        CommandList commands,
        TextureHandle backBuffer,
        in FrameContent content)
    {
        textures[BackBuffer.Index] = backBuffer;

        for (var i = 0; i < passes.Length; i++)
        {
            var pass = passes[i];

            foreach (ref readonly var barrier in barriers[i].AsSpan())
            {
                commands.Transition(GetTexture(barrier.Texture), barrier.Before, barrier.After);
            }

            if (i == 0 || passes[i - 1].Timing != pass.Timing)
            {
                commands.BeginTiming((int)pass.Timing);
            }

            if (pass.VolumeTarget != null)
            {
                pass.Draw(commands, content);
            }
            else
            {
                BeginRendering(commands, pass);
                pass.Draw(commands, content);
                commands.EndRendering();
            }

            if (i == passes.Length - 1 || passes[i + 1].Timing != pass.Timing)
            {
                commands.EndTiming((int)pass.Timing);
            }
        }

        commands.Transition(backBuffer, ResourceState.ColorTarget, ResourceState.Present);
    }

    public void Dispose() => DestroyTextures();

    /// <summary>Creates the textures again if the size of the window has changed.</summary>
    /// <param name="width">The width of the back buffer in pixels.</param>
    /// <param name="height">The height of the back buffer in pixels.</param>
    public void Resize(uint width, uint height)
    {
        if (size == (width, height))
        {
            return;
        }

        DestroyTextures();
        size = (width, height);

        for (var i = BackBuffer.Index + 1; i < textures.Length; i++)
        {
            textures[i] = CreateTexture(descriptions[i]);
        }
    }

    private TextureHandle CreateTexture(in TextureInfo description)
    {
        var (name, format, level, sampleCount, fixedSize, volume) = description;

        if (volume is { } volumeDescription)
        {
            return device.CreateVolume(volumeDescription, name);
        }

        var width = fixedSize > 0 ? fixedSize : Math.Max(size.Width >> level, 1);
        var height = fixedSize > 0 ? fixedSize : Math.Max(size.Height >> level, 1);

        return format == PixelFormat.Depth32Float
            ? device.CreateDepthTarget(width, height, name, sampleCount)
            : device.CreateRenderTarget(
                new TextureDescription(width, height, format) { SampleCount = sampleCount }, name);
    }

    private void DestroyTextures()
    {
        for (var i = BackBuffer.Index + 1; i < textures.Length; i++)
        {
            if (textures[i] != default)
            {
                device.Destroy(textures[i]);
                textures[i] = default;
            }
        }
    }

    private void BeginRendering(CommandList commands, GraphPass pass)
    {
        TextureHandle? depthTarget = pass.DepthTarget is { } depth ? GetTexture(depth) : null;

        if (pass.ColorTarget is { } colorTarget)
        {
            var attachment = new ColorAttachment(GetTexture(colorTarget), pass.ClearColor)
            {
                ResolveTarget = pass.ResolveTarget is { } resolveTarget ? GetTexture(resolveTarget) : null
            };

            commands.BeginRendering(attachment, depthTarget);
        }
        else
        {
            commands.BeginDepthRendering(depthTarget!.Value);
        }
    }

    private readonly record struct TextureInfo(
        string Name,
        PixelFormat Format,
        int Level,
        SampleCount SampleCount,
        uint FixedSize = 0,
        VolumeDescription? Volume = null);
}
