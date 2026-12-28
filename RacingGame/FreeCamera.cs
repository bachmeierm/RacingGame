using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;

namespace RacingGame;

/// <param name="Movement">The direction in camera space with a length of up to 1. Forward is -Z.</param>
/// <param name="Turn">The change of yaw (X, left is positive) and pitch (Y, up is positive) in radians.</param>
/// <param name="IsFast">Moves at a multiple of the normal speed.</param>
internal readonly record struct FreeCameraInput(Vector3 Movement, Vector2 Turn, bool IsFast);

/// <summary>A camera that flies freely through the world.</summary>
internal sealed class FreeCamera(WorldPosition position)
{
    private const float VerticalFieldOfView = 60f * MathF.PI / 180f;
    private const float MaxPitch = 89f * MathF.PI / 180f;
    private const float Speed = 10f;
    private const float FastSpeed = 60f;

    private float yaw;
    private float pitch;

    public WorldPosition Position { get; private set; } = position;

    public Quaternion Orientation => Quaternion.CreateFromYawPitchRoll(yaw, pitch, roll: 0f);

    public void Update(in FreeCameraInput input, float deltaTime)
    {
        yaw = MathF.IEEERemainder(yaw + input.Turn.X, MathF.Tau);
        pitch = Math.Clamp(pitch + input.Turn.Y, -MaxPitch, MaxPitch);

        var speed = input.IsFast ? FastSpeed : Speed;
        Position += Vector3.Transform(input.Movement, Orientation) * (speed * deltaTime);
    }

    public CameraView CreateView() => new(
        Orientation,
        VerticalFieldOfView,
        new Vector3(WrapToGroundPattern(Position.X), (float)Position.Y, WrapToGroundPattern(Position.Z)));

    private static float WrapToGroundPattern(double value) =>
        (float)Math.IEEERemainder(value, CameraView.GroundPatternSize);
}
