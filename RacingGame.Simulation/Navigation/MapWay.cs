using RacingGame.Simulation.Roads;

namespace RacingGame.Simulation.Navigation;

/// <summary>One direction of a road between two junctions.</summary>
/// <param name="Road">The road, which its opposite way shares.</param>
/// <param name="IsForward">Whether the way leads from the start of the road to its end.</param>
/// <param name="Start">The index of the junction where the way begins.</param>
/// <param name="End">The index of the junction where the way ends.</param>
/// <param name="Name">The name of the street.</param>
/// <param name="IsShortcut">Whether only those who hurry drive there.</param>
public readonly record struct MapWay(Road Road, bool IsForward, int Start, int End, string Name, bool IsShortcut)
{
    public int SampleCount => Road.Samples.Length;

    /// <summary>In meters.</summary>
    public float Length => Road.Samples[^1].Distance;

    /// <param name="index">From 0 at the start of the way.</param>
    /// <returns>The cross-section seen in the direction of the way.</returns>
    public RoadSample GetSample(int index)
    {
        if (IsForward)
        {
            return Road.Samples[index];
        }

        ref readonly var sample = ref Road.Samples[SampleCount - 1 - index];

        return sample with
        {
            Forward = -sample.Forward,
            Right = -sample.Right,
            Distance = Length - sample.Distance,
            LeftSide = sample.RightSide,
            RightSide = sample.LeftSide
        };
    }
}
