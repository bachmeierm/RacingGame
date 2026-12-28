namespace RacingGame.RHI.Vulkan;

internal static class Alignment
{
    /// <summary>Rounds up to a multiple of the alignment, which does not have to be a power of two.</summary>
    public static ulong AlignUp(ulong value, ulong alignment) => (value + alignment - 1) / alignment * alignment;
}
