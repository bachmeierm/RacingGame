using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation.Streets;

namespace RacingGame;

/// <summary>Decides how the surface of every street looks. It only depends on the streets, not on chance.</summary>
internal static class StreetLooks
{
    // Another street within this angle in radians continues ahead.
    private const float MaxAngleAhead = 0.6f;

    // Of ten names, so many have fresh asphalt, and so many have old asphalt.
    private const int FreshShare = 3;
    private const int OldShare = 3;

    /// <returns>The same for all streets with the same name, except in the harbor.</returns>
    public static StreetAsphalt GetAsphalt(StreetNetwork network, Street street)
    {
        ref readonly var middle = ref street.Road.GetSampleAt(street.Road.Length / 2f);

        if (network.GetBlockStyle(middle, isLeft: true) == BlockStyle.Harbor ||
            network.GetBlockStyle(middle, isLeft: false) == BlockStyle.Harbor)
        {
            return StreetAsphalt.Concrete;
        }

        return (GetHash(street.Line.Name) % 10) switch
        {
            < FreshShare => StreetAsphalt.Fresh,
            < FreshShare + OldShare => StreetAsphalt.Old,
            _ => StreetAsphalt.Common
        };
    }

    /// <returns>The surface of the widest street, because its traffic passes through.</returns>
    public static StreetAsphalt GetAsphalt(StreetNetwork network, StreetJunction junction) =>
        GetAsphalt(network, network.Streets[junction.Arms.MaxBy(arm => network.Streets[arm.Street].Line.Width).Street]);

    /// <returns>The directions in which cars can leave both ends of a street.</returns>
    public static StreetArrows GetArrows(StreetNetwork network, int street)
    {
        var line = network.Streets[street].Line;
        var start = GetArrows(network, line.Start, new StreetArm(street, IsStart: true));
        var end = GetArrows(network, line.End, new StreetArm(street, IsStart: false));

        return (start.IsLeft ? StreetArrows.StartLeft : 0) | (start.IsAhead ? StreetArrows.StartAhead : 0) |
               (start.IsRight ? StreetArrows.StartRight : 0) | (end.IsLeft ? StreetArrows.EndLeft : 0) |
               (end.IsAhead ? StreetArrows.EndAhead : 0) | (end.IsRight ? StreetArrows.EndRight : 0);
    }

    private static (bool IsLeft, bool IsAhead, bool IsRight) GetArrows(
        StreetNetwork network, int junction, StreetArm from)
    {
        var forward = -GetDirection(network, from);
        var right = Vector3.Cross(forward, Vector3.UnitY);
        var result = (IsLeft: false, IsAhead: false, IsRight: false);

        foreach (var arm in network.Junctions[junction].Arms)
        {
            // Nobody is sent through a wooden gate.
            if (arm == from || network.Streets[arm.Street].Line.IsShortcut)
            {
                continue;
            }

            var direction = GetDirection(network, arm);
            var angle = MathF.Atan2(Vector3.Dot(direction, right), Vector3.Dot(direction, forward));
            result.IsLeft |= angle < -MaxAngleAhead;
            result.IsAhead |= MathF.Abs(angle) <= MaxAngleAhead;
            result.IsRight |= angle > MaxAngleAhead;
        }

        return result;
    }

    /// <returns>The direction of a street away from the junction.</returns>
    private static Vector3 GetDirection(StreetNetwork network, StreetArm arm)
    {
        var samples = network.Streets[arm.Street].Road.Samples;
        return arm.IsStart ? samples[0].Forward : -samples[^1].Forward;
    }

    // The one of the runtime is different in every run.
    private static uint GetHash(string name)
    {
        var hash = 2166136261u;

        foreach (var letter in name)
        {
            hash = (hash ^ letter) * 16777619u;
        }

        return hash ^ (hash >> 15);
    }
}
