namespace RacingGame.Tests;

/// <summary>Measures the managed memory that the current thread allocates.</summary>
internal static class Allocations
{
    /// <returns>The value to compare with <see cref="GC.GetAllocatedBytesForCurrentThread"/> afterwards.</returns>
    public static long StartMeasuring()
    {
        // Waits for a collection in the background, which would otherwise add about 2 KB to the current thread.
        GC.Collect();

        return GC.GetAllocatedBytesForCurrentThread();
    }
}
