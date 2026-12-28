using System.Numerics;

namespace RacingGame.Simulation.Physics;

/// <summary>Finds contacts with the ground, an endless plane at height 0.</summary>
internal static class GroundCollision
{
    private const int CornerCount = 8;

    /// <param name="body">The body to test.</param>
    /// <param name="margin">The largest separation that still creates a contact.</param>
    /// <param name="contacts">Receives the contacts.</param>
    public static void Collide(in RigidBody body, float margin, ref ContactList contacts)
    {
        var height = (float)body.Pose.Position.Y;

        for (var i = 0; i < CornerCount; i++)
        {
            var sign = new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f);
            var corner = Vector3.Transform(sign * body.HalfSize, body.Pose.Orientation);
            var separation = height + corner.Y;

            if (separation <= margin)
            {
                contacts.Add(new Contact(corner, Vector3.UnitY, separation));
            }
        }
    }
}
