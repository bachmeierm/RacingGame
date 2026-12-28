using System.Runtime.InteropServices;

namespace RacingGame.RHI;

public abstract class CommandList
{
    /// <summary>The size every GPU supports for <see cref="SetConstants{T}"/>.</summary>
    public const int MaxConstantsSize = 128;

    public abstract void Transition(TextureHandle texture, ResourceState before, ResourceState after);

    /// <summary>Clears the attachment and draws to its full size. Y points up in clip space.</summary>
    public abstract void BeginRendering(in ColorAttachment colorAttachment);

    public abstract void EndRendering();

    public abstract void BindPipeline(PipelineHandle pipeline);

    /// <summary>Sets the push constants for the following draws.</summary>
    public void SetConstants<T>(in T constants)
        where T : unmanaged
    {
        SetConstants(MemoryMarshal.AsBytes(new ReadOnlySpan<T>(in constants)));
    }

    public abstract void Draw(uint vertexCount);

    protected abstract void SetConstants(ReadOnlySpan<byte> constants);
}
