using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Vehicles;

namespace RacingGame;

/// <summary>
/// The light that the lamps of a car cast on its surroundings. Both lamps of a pair are so close together that one light
/// in their middle looks the same.
/// </summary>
internal static class CarLights
{
    /// <summary>The number of lights that <see cref="Write"/> writes.</summary>
    public const int Count = 2;

    private const float TaillightRange = 14f;

    // Keeps the lights in front of the body, which would throw a shadow otherwise.
    private const float DistanceToBody = 0.1f;

    private static readonly Vector3 HeadlightColor = new(1f, 0.9f, 0.72f);
    private static readonly Vector3 TaillightColor = new(1f, 0.05f, 0.03f);

    // Slightly down, like dipped headlights.
    private static readonly Vector3 HeadlightDirection = Vector3.Normalize(new Vector3(0f, -0.05f, -1f));

    private static readonly float HeadlightOuterCosine = MathF.Cos(float.DegreesToRadians(42f));
    private static readonly float HeadlightInnerCosine = MathF.Cos(float.DegreesToRadians(5f));
    private static readonly float TaillightOuterCosine = MathF.Cos(float.DegreesToRadians(80f));
    private static readonly float TaillightInnerCosine = MathF.Cos(float.DegreesToRadians(10f));

    /// <returns>How bright the taillights are compared to those of a car that does not brake.</returns>
    public static float GetTaillightFactor(Vehicle vehicle) =>
        vehicle.Input.Brake > 0f || vehicle.Input.Handbrake ? 4f : 1f;

    /// <param name="vehicle">The car.</param>
    /// <param name="settings">The brightness and range.</param>
    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="interpolationAmount">The time between the last two steps of the simulation, from 0 to 1.</param>
    /// <param name="lights">Receives the headlights and then the taillights.</param>
    public static void Write(
        Vehicle vehicle,
        AtmosphereSettings settings,
        WorldPosition cameraPosition,
        float interpolationAmount,
        Span<SpotLight> lights)
    {
        var body = vehicle.GetInterpolatedPose(interpolationAmount);
        var position = body.Position - cameraPosition;
        var toBumper = new Vector3(0f, 0f, vehicle.Settings.BodyLength / 2f + DistanceToBody);

        lights[0] = new SpotLight(
            position + Vector3.Transform(-toBumper, body.Orientation),
            Vector3.Transform(HeadlightDirection, body.Orientation),
            HeadlightColor * settings.HeadlightBrightness,
            settings.HeadlightRange,
            HeadlightOuterCosine,
            HeadlightInnerCosine);

        lights[1] = new SpotLight(
            position + Vector3.Transform(toBumper, body.Orientation),
            Vector3.Transform(Vector3.UnitZ, body.Orientation),
            TaillightColor * settings.TaillightBrightness * GetTaillightFactor(vehicle),
            TaillightRange,
            TaillightOuterCosine,
            TaillightInnerCosine);
    }
}
