using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>Draws transparent particles with one instanced draw, in the given order.</summary>
internal sealed class ParticleRenderer(GraphicsDevice device, PixelFormat colorFormat) : IDisposable
{
    private const int VerticesPerParticle = 6;

    private readonly ScenePipeline pipeline = new(
        device,
        "Particle",
        new GraphicsPipelineDescription
        {
            ColorFormat = colorFormat,
            UsesDepth = true,
            UsesAlphaBlending = true,
            IsDoubleSided = true
        });

    /// <summary>Must be called before drawing and whenever the number of samples changes.</summary>
    public void CreatePipeline(SampleCount sampleCount) => pipeline.Create(sampleCount);

    public void Draw(
        CommandList commands,
        in FrameData<ViewConstants> view,
        ReadOnlySpan<ParticleInstance> particles)
    {
        if (particles.IsEmpty)
        {
            return;
        }

        var instances = device.AllocateFrameData<ParticleInstance>(particles.Length);
        particles.CopyTo(instances.Elements);

        commands.BindPipeline(pipeline.Handle);
        commands.SetConstants(new Constants(
            view.Buffer.Index, view.FirstElement, instances.Buffer.Index, instances.FirstElement));
        commands.Draw(VerticesPerParticle, (uint)particles.Length);
    }

    public void Dispose()
    {
        pipeline.Dispose();
    }

    /// <remarks>Must match Particle.hlsl.</remarks>
    private readonly record struct Constants(
        uint ViewBuffer,
        uint ViewIndex,
        uint ParticleBuffer,
        uint FirstParticle);
}
