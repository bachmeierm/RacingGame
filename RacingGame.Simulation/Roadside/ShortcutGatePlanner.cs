using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Streets;

namespace RacingGame.Simulation.Roadside;

/// <summary>Closes both ends of every shortcut with a wooden gate that cars break through.</summary>
public static class ShortcutGatePlanner
{
    // Behind the corner of the junction, in cross-sections.
    private const int Offset = 9;

    /// <param name="network">The streets.</param>
    public static StandingObject[] Place(StreetNetwork network)
    {
        var result = new List<StandingObject>();
        var halfSize = StandingObject.GetHalfSize(RoadsideKind.GatePlank);

        foreach (var street in network.Streets)
        {
            var samples = street.Road.Samples;

            if (!street.Line.IsShortcut || samples.Length <= 2 * Offset)
            {
                continue;
            }

            var count = Math.Max((int)MathF.Round(street.Line.Width / (2f * halfSize.X)), 1);

            foreach (var index in (ReadOnlySpan<int>)[Offset, samples.Length - 1 - Offset])
            {
                ref readonly var sample = ref samples[index];
                var pose = sample.GetPose(halfSize.Y);

                for (var i = 0; i < count; i++)
                {
                    var across = ((i + 0.5f) / count - 0.5f) * street.Line.Width;
                    result.Add(new StandingObject(
                        RoadsideKind.GatePlank, new Pose(pose.Position + sample.Right * across, pose.Orientation)));
                }
            }
        }

        return [.. result];
    }
}
