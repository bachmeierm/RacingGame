using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Buildings;
using RacingGame.Simulation.Roadside;

namespace RacingGame;

/// <summary>Shows the light of the lamps that do not move, and switches off those that were knocked over.</summary>
internal sealed class LampView(Renderer renderer)
{
    // The index of the object for each of the first lamps. The lamps of buildings follow them and never break.
    private readonly List<int> lampObjects = [];

    private StandingObject[]? shownObjects;
    private Building[]? shownBuildings;
    private AtmosphereSettings? shownSettings;
    private WorldPosition origin;
    private uint[] brokenLamps = [];

    /// <summary>Replaces all lamps if anything has changed. Only then it allocates memory.</summary>
    /// <param name="objects">What stands beside the roads.</param>
    /// <param name="buildings">The buildings with their shops and signs.</param>
    /// <param name="settings">How bright the lamps are.</param>
    public void Show(StandingObject[] objects, Building[] buildings, AtmosphereSettings settings)
    {
        if (objects == shownObjects && buildings == shownBuildings && ReferenceEquals(settings, shownSettings))
        {
            return;
        }

        (shownObjects, shownBuildings, shownSettings) = (objects, buildings, settings);

        origin = objects.Length > 0
            ? objects[0].Pose.Position
            : buildings.Length > 0 ? buildings[0].Position : default;
        renderer.SetLamps(LampLights.Create(origin, objects, buildings, settings, lampObjects));
        brokenLamps = new uint[(lampObjects.Count + 31) / 32];
    }

    /// <returns>The origin of the lamps relative to the camera.</returns>
    public Vector3 GetOrigin(WorldPosition cameraPosition) => origin - cameraPosition;

    /// <param name="world">Contains the shown objects.</param>
    /// <returns>One bit for each lamp that is off. Only valid until the next call.</returns>
    public ReadOnlySpan<uint> GetBrokenLamps(GameWorld world)
    {
        LampLights.FindBroken(world, lampObjects, brokenLamps);

        return brokenLamps;
    }
}
