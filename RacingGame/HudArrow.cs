using System.Numerics;
using ImGuiNET;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;

namespace RacingGame;

/// <summary>An arrow on top of the picture that points to a place in the world. Does not allocate.</summary>
internal static class HudArrow
{
    /// <param name="center">The middle in pixels.</param>
    /// <param name="size">Half of its length in pixels.</param>
    /// <param name="player">The place and the direction of the player. Upwards means straight ahead.</param>
    /// <param name="target">The place to point at.</param>
    /// <param name="color">The color as ImGui packs it.</param>
    public static void Draw(Vector2 center, float size, in Pose player, WorldPosition target, uint color)
    {
        var local = Vector3.Transform(target - player.Position, Quaternion.Conjugate(player.Orientation));
        var direction = new Vector2(local.X, local.Z);
        direction = direction.LengthSquared() > 0.01f ? Vector2.Normalize(direction) : -Vector2.UnitY;
        var side = new Vector2(-direction.Y, direction.X) * (size * 0.7f);

        ImGui.GetBackgroundDrawList().AddTriangleFilled(
            center + direction * size, center - direction * size + side, center - direction * size - side, color);
    }
}
