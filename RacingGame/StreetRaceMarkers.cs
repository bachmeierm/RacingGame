using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Races;

namespace RacingGame;

/// <summary>Marks the starts of all races in the city, and during a race the next gate of the player.</summary>
internal static class StreetRaceMarkers
{
    private const int BoxesPerGate = 4;

    // From further away, the beams of all starts would only confuse the player.
    private const float MaxDistance = 600f;

    /// <summary>The color of everything that belongs to Mara.</summary>
    public static readonly Vector3 BossGlow = new(2f, 0.3f, 3f);

    private static readonly Vector3 GateGlow = new(3f, 1f, 0.15f);

    /// <returns>The most boxes at the same time.</returns>
    public static int GetCapacity(StreetRaces races) => races.Events.Length * BoxesPerGate;

    /// <param name="races">What to mark.</param>
    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="target">Receives the boxes.</param>
    /// <returns>Their number.</returns>
    public static int Write(StreetRaces races, WorldPosition cameraPosition, Span<BoxInstance> target)
    {
        if (races.Current is { } race)
        {
            return race.Phase == StreetRacePhase.Finished
                ? 0
                : WriteGate(race.Course.Gates[race.PlayerGate], GateGlow, cameraPosition, target);
        }

        var count = 0;

        foreach (var offered in races.Events)
        {
            if (races.IsOffered(offered) && (offered.Start - cameraPosition).Length() < MaxDistance)
            {
                count += WriteGate(
                    offered.Course.Gates[0],
                    offered.Plan.IsBossRace ? BossGlow : GetGlow(offered.Plan.Kind),
                    cameraPosition,
                    target[count..]);
            }
        }

        return count;
    }

    // The same colors as on the maps.
    private static Vector3 GetGlow(StreetRaceKind kind) => kind switch
    {
        StreetRaceKind.Sprint => GateGlow,
        StreetRaceKind.Circuit => new Vector3(0.15f, 1.6f, 3f),
        StreetRaceKind.Checkpoint => new Vector3(2.6f, 2.1f, 0.2f),
        StreetRaceKind.Drift => new Vector3(2.6f, 0.2f, 1.7f),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, message: null)
    };

    private static int WriteGate(
        in RaceGate gate, Vector3 glow, WorldPosition cameraPosition, Span<BoxInstance> target)
    {
        var orientation = gate.Pose.Orientation;
        var center = gate.Pose.Position - cameraPosition;
        var side = Vector3.Transform(Vector3.UnitX, orientation) * gate.HalfWidth;

        // Beams on both sides show the way through a gate from afar.
        target[0] = GlowingPost.Create(center - side, orientation, glow);
        target[1] = GlowingPost.Create(center + side, orientation, glow);
        target[2] = GlowingPost.CreateBeam(center - side, orientation, glow);
        target[3] = GlowingPost.CreateBeam(center + side, orientation, glow);

        return BoxesPerGate;
    }
}
