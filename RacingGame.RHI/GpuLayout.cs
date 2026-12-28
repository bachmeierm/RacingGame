using System.Diagnostics;

namespace RacingGame.RHI;

internal static class GpuLayout
{
    /// <summary>
    /// Rejects types whose fields .NET may reorder, such as tuples. Shaders would read their fields at wrong offsets,
    /// and a wrong buffer index can crash the GPU.
    /// </summary>
    [Conditional("DEBUG")]
    public static void ThrowIfUnpredictable<T>()
        where T : unmanaged
    {
        if (typeof(T).IsAutoLayout)
        {
            throw new ArgumentException($"{typeof(T)} has no fixed field order. Use a struct with sequential layout.");
        }
    }
}
