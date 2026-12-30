using System.Numerics;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame;

/// <summary>
/// Flies from the view of the player to a car that they have wrecked, watches how it tumbles, and flies back. The flight
/// shows that it is the other car that has crashed.
/// </summary>
/// <param name="settings">How time passes meanwhile. The shot ends together with the slow motion.</param>
internal sealed class TakedownShot(SlowMotionSettings settings)
{
    // In seconds.
    private const float FlightThereTime = 0.35f;
    private const float FlightBackTime = 0.5f;

    // The camera flies above the car of the player instead of through it, in meters.
    private const float FlightHeight = 1.2f;

    private readonly ActionCamera camera = new(distance: 5.2f, fieldOfView: 40f * MathF.PI / 180f);
    private readonly float duration = settings.Duration + settings.FadeDuration;
    private Vehicle? victim;
    private float time;
    private bool canFlyThere;
    private bool? canFlyBack;

    /// <summary>Whether it shows something instead of the usual camera.</summary>
    public bool IsActive => victim != null;

    /// <param name="world">The camera does not enter its surfaces.</param>
    /// <param name="wreck">The car to watch.</param>
    /// <param name="start">Where the camera is.</param>
    public void Start(GameWorld world, Vehicle wreck, WorldPosition start)
    {
        victim = wreck;
        time = 0f;
        var position = wreck.Body.Pose.Position;

        // Close to the current direction of view, so that the player keeps the orientation.
        camera.Start(world, position, start - position);
        canFlyThere = IsFree(world, start, position);
        canFlyBack = null;
    }

    public void Stop() => victim = null;

    /// <summary>Must be called in every frame in which the game runs.</summary>
    /// <param name="deltaTime">The real time since the last frame in seconds.</param>
    public void Advance(float deltaTime)
    {
        time += deltaTime;

        if (time >= duration)
        {
            Stop();
        }
    }

    /// <summary>Must be called in every frame while it is active.</summary>
    /// <param name="world">The camera does not enter its surfaces.</param>
    /// <param name="interpolationAmount">The time between the last two steps of the simulation, from 0 to 1.</param>
    /// <param name="playerView">What the player would see otherwise.</param>
    /// <param name="realTime">The time since the last frame in seconds.</param>
    /// <param name="gameTime">The time that has passed in the game.</param>
    /// <returns>The pose of the camera and its vertical angle of view in radians.</returns>
    public (Pose Pose, float FieldOfView) Update(
        GameWorld world,
        float interpolationAmount,
        (Pose Pose, float FieldOfView) playerView,
        float realTime,
        float gameTime)
    {
        camera.Update(world, victim!.GetInterpolatedPose(interpolationAmount).Position, realTime, gameTime);
        var view = camera.View;
        var weight = 1f;

        if (time < FlightThereTime)
        {
            weight = canFlyThere ? time / FlightThereTime : 1f;
        }
        else if (time > duration - FlightBackTime)
        {
            // A house in between would fill the picture, so the camera jumps then.
            canFlyBack ??= IsFree(world, playerView.Pose.Position, view.Pose.Position);
            weight = canFlyBack.Value ? (duration - time) / FlightBackTime : 0f;
        }

        return Blend(playerView, view, Math.Clamp(weight, 0f, 1f));
    }

    private static (Pose Pose, float FieldOfView) Blend(
        in (Pose Pose, float FieldOfView) from, in (Pose Pose, float FieldOfView) to, float weight)
    {
        var smooth = weight * weight * (3f - 2f * weight);
        var height = Vector3.UnitY * (MathF.Sin(smooth * MathF.PI) * FlightHeight);
        var position = from.Pose.Position + (to.Pose.Position - from.Pose.Position) * smooth + height;
        var orientation = Quaternion.Slerp(from.Pose.Orientation, to.Pose.Orientation, smooth);

        return (new Pose(position, orientation), float.Lerp(from.FieldOfView, to.FieldOfView, smooth));
    }

    private static bool IsFree(GameWorld world, WorldPosition from, WorldPosition to)
    {
        var way = to - from;
        var distance = way.Length();

        return distance < 1f || !world.TryCastRay(from, way / distance, distance - 0.5f, out _);
    }
}
