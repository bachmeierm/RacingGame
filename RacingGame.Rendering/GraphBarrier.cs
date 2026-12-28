using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>A change of state that a texture needs before a pass.</summary>
internal readonly record struct GraphBarrier(GraphTexture Texture, ResourceState Before, ResourceState After)
{
    /// <summary>
    /// Finds the barriers of all passes. The validation of Vulkan does not notice a missing barrier in front of a
    /// bindless texture, so mistakes in the passes have to be found here.
    /// </summary>
    /// <param name="passes">The passes in the order of their execution.</param>
    /// <param name="textureCount">The number of textures. Their contents are not kept between frames.</param>
    /// <returns>The barriers in front of each pass.</returns>
    /// <exception cref="ArgumentException">A pass uses contents that do not exist.</exception>
    public static GraphBarrier[][] Plan(IReadOnlyList<GraphPass> passes, int textureCount)
    {
        var states = new ResourceState[textureCount];
        var hasContents = new bool[textureCount];
        var result = new GraphBarrier[passes.Count][];

        for (var i = 0; i < passes.Count; i++)
        {
            result[i] = Plan(passes[i], i, states, hasContents);
        }

        return result;
    }

    private static GraphBarrier[] Plan(GraphPass pass, int number, ResourceState[] states, bool[] hasContents)
    {
        var barriers = new List<GraphBarrier>();

        foreach (var texture in pass.Reads)
        {
            if (texture == pass.ColorTarget ||
                texture == pass.DepthTarget ||
                texture == pass.ResolveTarget ||
                texture == pass.VolumeTarget)
            {
                throw new ArgumentException($"Pass {number} reads texture {texture.Index} while drawing to it.");
            }

            if (!hasContents[texture.Index])
            {
                throw new ArgumentException($"Pass {number} reads texture {texture.Index}, which has no contents.");
            }

            // Reading twice in a row needs no barrier.
            if (states[texture.Index] != ResourceState.ShaderRead)
            {
                Change(texture, ResourceState.ShaderRead);
            }
        }

        if (pass.ColorTarget is { } colorTarget)
        {
            if (pass.ClearColor == null && !hasContents[colorTarget.Index])
            {
                throw new ArgumentException(
                    $"Pass {number} draws on top of texture {colorTarget.Index}, which has no contents.");
            }

            Change(colorTarget, ResourceState.ColorTarget);
            hasContents[colorTarget.Index] = pass.ResolveTarget == null;
        }

        if (pass.ResolveTarget is { } resolveTarget)
        {
            Change(resolveTarget, ResourceState.ColorTarget);
            hasContents[resolveTarget.Index] = true;
        }

        if (pass.DepthTarget is { } depthTarget)
        {
            Change(depthTarget, ResourceState.DepthTarget);
            hasContents[depthTarget.Index] = pass.ColorTarget == null;
        }

        if (pass.VolumeTarget is { } volumeTarget)
        {
            Change(volumeTarget, ResourceState.ShaderWrite);
            hasContents[volumeTarget.Index] = true;
        }

        return [.. barriers];

        void Change(GraphTexture texture, ResourceState state)
        {
            barriers.Add(new GraphBarrier(texture, states[texture.Index], state));
            states[texture.Index] = state;
        }
    }
}
