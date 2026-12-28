using System.Numerics;
using NUnit.Framework;
using RacingGame.Rendering;
using RacingGame.RHI;

namespace RacingGame.Tests.Rendering;

public sealed class GraphBarrierTests
{
    private const int TextureCount = 4;

    private static readonly GraphTexture Scene = new(1);
    private static readonly GraphTexture Blurred = new(2);
    private static readonly GraphTexture Depth = new(3);

    [Test]
    public void EveryChangeOfUseHasABarrier()
    {
        var barriers = GraphBarrier.Plan(
            [
                Clear(Scene) with { DepthTarget = Depth },
                Clear(Blurred) with { Reads = [Scene] },
                Clear(RenderGraph.BackBuffer) with { Reads = [Scene, Blurred] }
            ],
            TextureCount);

        Assert.That(barriers[0], Is.EqualTo(new[]
        {
            new GraphBarrier(Scene, ResourceState.Undefined, ResourceState.ColorTarget),
            new GraphBarrier(Depth, ResourceState.Undefined, ResourceState.DepthTarget)
        }));
        Assert.That(barriers[1], Is.EqualTo(new[]
        {
            new GraphBarrier(Scene, ResourceState.ColorTarget, ResourceState.ShaderRead),
            new GraphBarrier(Blurred, ResourceState.Undefined, ResourceState.ColorTarget)
        }));

        // The scene can already be read.
        Assert.That(barriers[2], Is.EqualTo(new[]
        {
            new GraphBarrier(Blurred, ResourceState.ColorTarget, ResourceState.ShaderRead),
            new GraphBarrier(RenderGraph.BackBuffer, ResourceState.Undefined, ResourceState.ColorTarget)
        }));
    }

    [Test]
    public void DrawingTwiceToTheSameTextureHasABarrier()
    {
        var barriers = GraphBarrier.Plan([Clear(Scene), DrawOnTop(Scene)], TextureCount);

        Assert.That(barriers[1], Is.EqualTo(new[]
        {
            new GraphBarrier(Scene, ResourceState.ColorTarget, ResourceState.ColorTarget)
        }));
    }

    [Test]
    public void DrawingOnTopOfATextureThatWasReadKeepsItsContents()
    {
        var barriers = GraphBarrier.Plan(
            [Clear(Scene), Clear(Blurred) with { Reads = [Scene] }, DrawOnTop(Scene) with { Reads = [Blurred] }],
            TextureCount);

        Assert.That(
            barriers[2],
            Does.Contain(new GraphBarrier(Scene, ResourceState.ShaderRead, ResourceState.ColorTarget)));
    }

    [Test]
    public void MissingContentsAreRejected()
    {
        AssertRejected(Clear(Blurred) with { Reads = [Scene] });
        AssertRejected(DrawOnTop(Scene));
        AssertRejected(Clear(Scene) with { DepthTarget = Depth }, Clear(Blurred) with { Reads = [Depth] });
    }

    [Test]
    public void AfterResolvingOnlyTheResultCanBeRead()
    {
        var resolving = Clear(Scene) with { ResolveTarget = Blurred };
        var barriers = GraphBarrier.Plan(
            [resolving, Clear(RenderGraph.BackBuffer) with { Reads = [Blurred] }], TextureCount);

        Assert.That(barriers[0], Does.Contain(
            new GraphBarrier(Blurred, ResourceState.Undefined, ResourceState.ColorTarget)));
        Assert.That(barriers[1], Does.Contain(
            new GraphBarrier(Blurred, ResourceState.ColorTarget, ResourceState.ShaderRead)));

        AssertRejected(resolving, Clear(RenderGraph.BackBuffer) with { Reads = [Scene] });
        AssertRejected(resolving, DrawOnTop(Scene));
    }

    [Test]
    public void DepthCanBeReadIfItWasDrawnWithoutColors()
    {
        var shadows = new GraphPass(RenderPass.Shadows, ColorTarget: null, Draw) { DepthTarget = Depth };
        var barriers = GraphBarrier.Plan([shadows, Clear(Scene) with { Reads = [Depth] }], TextureCount);

        Assert.That(barriers[0], Is.EqualTo(new[]
        {
            new GraphBarrier(Depth, ResourceState.Undefined, ResourceState.DepthTarget)
        }));
        Assert.That(barriers[1], Does.Contain(
            new GraphBarrier(Depth, ResourceState.DepthTarget, ResourceState.ShaderRead)));
    }

    [Test]
    public void AComputedVolumeCanBeReadByLaterPasses()
    {
        var computing = new GraphPass(RenderPass.Fog, ColorTarget: null, Draw) { VolumeTarget = Blurred };
        var barriers = GraphBarrier.Plan([computing, Clear(Scene) with { Reads = [Blurred] }], TextureCount);

        Assert.That(barriers[0], Is.EqualTo(new[]
        {
            new GraphBarrier(Blurred, ResourceState.Undefined, ResourceState.ShaderWrite)
        }));
        Assert.That(barriers[1], Does.Contain(
            new GraphBarrier(Blurred, ResourceState.ShaderWrite, ResourceState.ShaderRead)));
    }

    [Test]
    public void ReadingTheTargetIsRejected()
    {
        AssertRejected(new GraphPass(RenderPass.Fog, ColorTarget: null, Draw)
        {
            VolumeTarget = Blurred,
            Reads = [Blurred]
        });
        AssertRejected(Clear(Scene), Clear(Scene) with { Reads = [Scene] });
    }

    private static void AssertRejected(params GraphPass[] passes)
    {
        Assert.That(() => GraphBarrier.Plan(passes, TextureCount), Throws.ArgumentException);
    }

    private static GraphPass Clear(GraphTexture target) => DrawOnTop(target) with { ClearColor = Vector4.Zero };

    private static GraphPass DrawOnTop(GraphTexture target) => new(RenderPass.Scene, target, Draw);

    private static void Draw(CommandList commands, in FrameContent content)
    {
    }
}
