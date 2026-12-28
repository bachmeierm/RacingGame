namespace RacingGame.RHI;

public abstract class CommandList
{
    public abstract void Transition(TextureHandle texture, ResourceState before, ResourceState after);

    public abstract void BeginRendering(in ColorAttachment colorAttachment);

    public abstract void EndRendering();
}
