using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Nature;
using RacingGame.Simulation.Physics;

namespace RacingGame.Editor;

/// <summary>
/// Plants or erases below the mouse while the button is held. With Shift it always erases. A stroke is one step that
/// can be undone.
/// </summary>
internal sealed class NaturePaint(EditHistory<TrackData> history)
{
    // The share of the size by which neighbors differ.
    private const float SizeVariation = 0.35f;

    // Each frame tries this many random places, so a brush needs a moment to fill its area.
    private const int AttemptsPerFrame = 12;

    private readonly Random random = new();
    private WorldPosition? target;

    public NatureKind Kind { get; set; }

    /// <summary>Removes all kinds instead of planting.</summary>
    public bool IsErasing { get; set; }

    /// <summary>The radius in meters.</summary>
    public float Radius { get; set; } = 12f;

    /// <summary>The smallest distance between two neighbors in meters.</summary>
    public float Distance { get; set; } = 5f;

    /// <summary>The average size.</summary>
    public float Size { get; set; } = 1f;

    public bool IsPainting { get; private set; }

    /// <param name="input">The mouse and the camera.</param>
    /// <param name="visibleTerrain">The terrain with the road.</param>
    /// <param name="clearance">Keeps the road free.</param>
    public void Update(in EditorInput input, HeightField visibleTerrain, RoadClearance clearance)
    {
        target = !input.IsOverWindow && input.Ray.TryHitTerrain(visibleTerrain, out var hit) ? hit : null;

        if (input.IsPressed && target is { } center)
        {
            var objects = history.Current.Nature;
            var changed = IsErasing || input.IsShiftPressed
                ? objects.Where(item => !IsNear(item, center.X, center.Z, Radius)).ToArray()
                : Plant(objects, center, visibleTerrain, clearance);

            // Painting where nothing changes must not become a step.
            if (changed.Length != objects.Length)
            {
                history.Preview(history.Current with { Nature = changed });
            }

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

    private static bool IsNear(in NatureObject item, double x, double z, float distance)
    {
        var (offsetX, offsetZ) = (item.X - x, item.Z - z);
        return offsetX * offsetX + offsetZ * offsetZ < distance * distance;
    }

    private NatureObject[] Plant(
        NatureObject[] objects,
        WorldPosition center,
        HeightField visibleTerrain,
        RoadClearance clearance)
    {
        // Only these can be too close to a new one.
        var neighbors = objects.Where(item => IsNear(item, center.X, center.Z, Radius + Distance)).ToList();
        var added = new List<NatureObject>();

        for (var i = 0; i < AttemptsPerFrame; i++)
        {
            // The root spreads the places evenly over the area.
            var radius = Radius * MathF.Sqrt(random.NextSingle());
            var (sine, cosine) = MathF.SinCos(random.NextSingle() * MathF.Tau);
            var item = new NatureObject(
                Kind,
                (float)(center.X + radius * cosine),
                (float)(center.Z + radius * sine),
                random.NextSingle() * MathF.Tau,
                Math.Clamp(
                    Size * (1f + (random.NextSingle() * 2f - 1f) * SizeVariation),
                    NatureObject.MinScale,
                    NatureObject.MaxScale));

            if (visibleTerrain.TryGetHeight(item.X, item.Z, out _) &&
                clearance.Get(item.X, item.Z) >= PlacedNature.GetMinClearance(item.Kind, item.Scale) &&
                !neighbors.Exists(neighbor => IsNear(neighbor, item.X, item.Z, Distance)))
            {
                neighbors.Add(item);
                added.Add(item);
            }
        }

        return [.. objects, .. added];
    }
}
