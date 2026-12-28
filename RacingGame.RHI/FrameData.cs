namespace RacingGame.RHI;

/// <summary>
/// Memory for data that is written once per frame. Only valid until <see cref="GraphicsDevice.EndFrame"/>.
/// </summary>
/// <param name="elements">Write only: the memory may be on the GPU, where reading is very slow.</param>
/// <param name="buffer">The buffer that contains the elements.</param>
/// <param name="firstElement">The index of the first element in the buffer.</param>
public readonly ref struct FrameData<T>(Span<T> elements, BufferHandle buffer, uint firstElement)
    where T : unmanaged
{
    public Span<T> Elements { get; } = elements;

    public BufferHandle Buffer { get; } = buffer;

    public uint FirstElement { get; } = firstElement;
}
