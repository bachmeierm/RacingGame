using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;

namespace RacingGame.Editor;

/// <summary>Shapes the terrain below the mouse while the button is held.</summary>
internal sealed class TerrainPaint(EditHistory<TrackData> history)
{
    private WorldPosition? target;

    public TerrainTool Tool { get; set; }

    /// <summary>The radius in meters.</summary>
    public float Radius { get; set; } = 15f;

    /// <summary>The change per second in the middle in meters.</summary>
    public float Strength { get; set; } = 6f;

    public bool IsPainting { get; private set; }

    /// <param name="input">The mouse and the camera.</param>
    /// <param name="visibleTerrain">The terrain with the road.</param>
    /// <param name="deltaTime">The time since the last frame in seconds.</param>
    public void Update(in EditorInput input, HeightField visibleTerrain, float deltaTime)
    {
        target = !input.IsOverWindow && input.Ray.TryHitTerrain(visibleTerrain, out var hit) ? hit : null;

        if (input.IsPressed && target != null)
        {
            var track = history.Current;
            history.Preview(track with
            {
                Terrain = TerrainBrush.Apply(track.Terrain, Tool, target.Value, Radius, Strength * deltaTime)
            });
            IsPainting = true;
        }
        else if (!input.IsPressed && IsPainting)
        {
            history.Commit();
            IsPainting = false;
        }
    }

    /// <summary>Shows the edge of the brush.</summary>
    public void AddMarkers(WorldPosition cameraPosition, HeightField visibleTerrain, List<BoxInstance> markers)
    {
        if (target is { } center)
        {
            EditorHandles.AddCircle(center, Radius, visibleTerrain, cameraPosition, markers);
        }
    }
}
