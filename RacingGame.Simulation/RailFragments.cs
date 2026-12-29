using System.Numerics;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;

namespace RacingGame.Simulation;

/// <summary>Turns the parts of broken guardrails into fragments.</summary>
/// <param name="fragments">Receives the parts.</param>
/// <param name="parts">The parts of all guardrails, ordered by piece.</param>
internal sealed class RailFragments(FragmentPool fragments, RailPart[] parts)
{
    private const float PartMass = 8f;
    private const float PartFriction = 0.5f;

    // A part gets at least this share of the velocity of the car. The rest of the values are shares of its speed.
    private const float MinVelocityShare = 0.5f;
    private const float MaxRise = 0.15f;
    private const float MaxSpread = 0.08f;

    // In rad/s.
    private const float MaxSpin = 9f;

    /// <summary>Lets the parts of a broken piece fly away.</summary>
    public void Add(in BarrierBreak impact)
    {
        for (var i = FindFirstPart(impact.Piece); i < parts.Length && parts[i].Piece == impact.Piece; i++)
        {
            fragments.Add(new Fragment(FragmentKind.RailPart, i), CreateBody(i, impact.Velocity));
        }
    }

    /// <returns>A random value from 0 to 1. The same part always gets the same one, so runs are repeatable.</returns>
    private static float GetRandom(int part, int purpose)
    {
        var hash = (uint)(part * 374761393 + purpose * 668265263);
        hash = (hash ^ (hash >> 13)) * 1274126177;

        return ((hash ^ (hash >> 16)) & 0xFFFF) / 65535f;
    }

    private int FindFirstPart(int piece)
    {
        var low = 0;
        var high = parts.Length;

        while (low < high)
        {
            var middle = (low + high) / 2;

            if (parts[middle].Piece < piece)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    private RigidBody CreateBody(int index, Vector3 velocity)
    {
        ref readonly var part = ref parts[index];
        var speed = velocity.Length();
        var along = Vector3.Transform(Vector3.UnitZ, part.Pose.Orientation);
        var spin = new Vector3(GetRandom(index, 3), GetRandom(index, 4), GetRandom(index, 5)) * 2f - Vector3.One;

        return new RigidBody(part.Pose, part.HalfSize, PartMass, PartFriction)
        {
            LinearVelocity = velocity * float.Lerp(MinVelocityShare, 1f, GetRandom(index, 0)) +
                             Vector3.UnitY * (speed * MaxRise * GetRandom(index, 1)) +
                             along * (speed * MaxSpread * (GetRandom(index, 2) * 2f - 1f)),
            AngularVelocity = spin * MaxSpin
        };
    }
}
