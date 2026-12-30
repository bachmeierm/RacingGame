using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Streets;

namespace RacingGame.Editor;

/// <summary>
/// Selects, moves, adds and removes junctions, bends, streets and blocks. Dragging moves a point horizontally, with
/// Shift only up and down. A click with Shift connects the selected junction with another one.
/// </summary>
internal sealed class StreetTool(EditHistory<TrackData> history)
{
    // Handles float above the street.
    private const float HandleHeight = 1.5f;

    // In pixels. Smaller movements are clicks.
    private const float MinDragDistance = 4f;

    // The distance between the markers around the selected block or along the selected street in meters.
    private const float MarkerDistance = 6f;
    private const float MarkerSize = 0.4f;

    private static readonly Vector3 MarkerColor = new(1f, 0.3f, 0.02f);

    private Drag? drag;
    private WorldPosition? target;

    /// <summary>Block numbers belong to the visible network, all others to the plan.</summary>
    public StreetSelection Selection { get; private set; }

    public bool IsDragging => drag != null;

    /// <summary>Junctions without a street are not possible, and the first one belongs to the road.</summary>
    public bool CanRemove => Selection.Part switch
    {
        StreetPart.Bend => true,
        StreetPart.Street => Plan.Streets.Length > 1,
        StreetPart.Junction => Selection.Index > 0 &&
            Plan.Streets.Any(street => street.Start != Selection.Index && street.End != Selection.Index),
        _ => false
    };

    private StreetPlan Plan => history.Current.Streets!;

    /// <param name="input">The mouse and the camera.</param>
    /// <param name="network">The visible streets.</param>
    /// <param name="visibleTerrain">The terrain with the streets.</param>
    public void Update(in EditorInput input, StreetNetwork network, HeightField visibleTerrain)
    {
        if (!Exists(Selection, network))
        {
            // Undoing may have removed it.
            Selection = default;
        }

        target = input.IsOverWindow ? null : FindTarget(input.Ray, network, visibleTerrain);

        if (drag == null)
        {
            if (input.IsPressed)
            {
                Press(input, network);
            }
        }
        else if (input.IsPressed)
        {
            Move(input, drag);
        }
        else
        {
            history.Commit();
            drag = null;
        }
    }

    public void AddMarkers(WorldPosition cameraPosition, StreetNetwork network, List<BoxInstance> markers)
    {
        foreach (var (part, position) in GetPoints())
        {
            markers.Add(EditorHandles.CreateHandle(GetHandle(position), part == Selection, cameraPosition));
        }

        if (!Exists(Selection, network))
        {
            return;
        }

        if (Selection.Part == StreetPart.Block)
        {
            var outline = network.Blocks[Selection.Index].Outline;

            for (var i = 0; i < outline.Length; i++)
            {
                AddLine(outline[i], outline[(i + 1) % outline.Length]);
            }
        }
        else if (Selection.Part == StreetPart.Street)
        {
            var sections = network.Streets[Selection.Index].Sections;

            for (var i = 0; i < sections.Length - 1; i++)
            {
                AddLine(sections[i].GetPoint(0f), sections[i + 1].GetPoint(0f));
            }
        }

        void AddLine(Vector3 from, Vector3 to)
        {
            var count = (int)MathF.Ceiling(Vector3.Distance(from, to) / MarkerDistance);

            for (var i = 0; i < count; i++)
            {
                var position = network.Origin + Vector3.Lerp(from, to, (float)i / count);
                markers.Add(EditorHandles.CreateMarker(position - cameraPosition, MarkerSize, MarkerColor));
            }
        }
    }

    public static WorldPosition GetHandle(in StreetPoint point) =>
        point.GetPosition() + new Vector3(0f, HandleHeight, 0f);

    /// <summary>
    /// Adds a street from the selected junction to a new one below the mouse, or a bend below the mouse to the selected
    /// street.
    /// </summary>
    public void Insert(StreetNetwork network)
    {
        if (target is not { } position)
        {
            return;
        }

        var point = new StreetPoint(position.X, position.Y, position.Z);

        if (Selection.Part == StreetPart.Junction)
        {
            SetPlan(StreetEditing.Extend(Plan, Selection.Index, point, GetStyle(Selection.Index)));
            Selection = new StreetSelection(StreetPart.Junction, Plan.Junctions.Length - 1);
        }
        else if (Selection.Part is StreetPart.Street or StreetPart.Bend)
        {
            var street = Selection.Index;
            var bend = GetNewBend(network.Streets[street], position);
            SetPlan(StreetEditing.InsertBend(Plan, street, bend, point));
            Selection = new StreetSelection(StreetPart.Bend, street, bend);
        }

        history.Commit();
    }

    public void RemoveSelection()
    {
        if (!CanRemove)
        {
            return;
        }

        SetPlan(Selection.Part switch
        {
            StreetPart.Junction => StreetEditing.RemoveJunction(Plan, Selection.Index),
            StreetPart.Street => StreetEditing.RemoveStreet(Plan, Selection.Index),
            _ => StreetEditing.RemoveBend(Plan, Selection.Index, Selection.Bend)
        });
        history.Commit();
        Selection = default;
    }

    /// <summary>Turns the selected bend into a junction.</summary>
    public void SplitStreet()
    {
        if (Selection.Part == StreetPart.Bend)
        {
            SetPlan(StreetEditing.Split(Plan, Selection.Index, Selection.Bend));
            history.Commit();
            Selection = new StreetSelection(StreetPart.Junction, Plan.Junctions.Length - 1);
        }
    }

    /// <summary>Changes the selected street. Changes in a row count as one until they are committed.</summary>
    public void ChangeStreet(Func<StreetLine, StreetLine> change) =>
        SetPlan(StreetEditing.SetStreet(Plan, Selection.Index, change(Plan.Streets[Selection.Index])));

    /// <summary>Changes the selected bend. Changes in a row count as one until they are committed.</summary>
    public void ChangeBend(Func<StreetPoint, StreetPoint> change) => SetPlan(StreetEditing.SetBend(
        Plan, Selection.Index, Selection.Bend, change(Plan.Streets[Selection.Index].Points[Selection.Bend])));

    /// <summary>Renames the selected street together with all that share its name.</summary>
    public void RenameStreet(string name)
    {
        SetPlan(StreetEditing.Rename(Plan, Selection.Index, name));
        history.Commit();
    }

    /// <param name="network">The visible streets.</param>
    /// <param name="style">The new style of the selected block, or null to leave it empty.</param>
    public void SetBlockStyle(StreetNetwork network, BlockStyle? style)
    {
        var block = network.Blocks[Selection.Index];
        var point = block.Point is { } index ? Plan.Blocks[index] : default;

        if (block.Point == null)
        {
            var center = network.Origin + block.GetInnerPoint();
            point = new BlockPoint(center.X, center.Z, default);
        }

        SetBlock(network, style is { } changed ? point with { Style = changed } : null);
    }

    /// <param name="network">The visible streets.</param>
    /// <param name="point">Describes the selected block, or null to leave it empty.</param>
    public void SetBlock(StreetNetwork network, BlockPoint? point)
    {
        SetPlan(StreetEditing.SetBlock(Plan, network.Blocks[Selection.Index].Point, point));
        history.Commit();
    }

    /// <returns>The ground or the street below the mouse, whichever comes first. Null if there is nothing.</returns>
    private static WorldPosition? FindTarget(MouseRay ray, StreetNetwork network, HeightField terrain)
    {
        WorldPosition? closest = ray.TryHitTerrain(terrain, out var ground) ? ground : null;
        var closestDistance = closest is { } place ? (place - ray.Origin).Length() : float.PositiveInfinity;

        foreach (var street in network.Streets)
        {
            var reach = street.Line.Width / 2f + street.Line.SidewalkWidth;

            foreach (ref readonly var sample in street.Road.Samples)
            {
                if (!ray.TryHitPlane(sample.Center, sample.Up, out var hit))
                {
                    continue;
                }

                var offset = hit - sample.Center;
                var distance = (hit - ray.Origin).Length();

                if (distance < closestDistance && MathF.Abs(Vector3.Dot(offset, sample.Right)) < reach &&
                    MathF.Abs(Vector3.Dot(offset, sample.Forward)) < Road.SampleDistance)
                {
                    (closest, closestDistance) = (hit, distance);
                }
            }
        }

        return closest;
    }

    /// <returns>Where a new bend belongs between the others.</returns>
    private static int GetNewBend(Street street, WorldPosition position)
    {
        var sample = street.Road.FindClosestSample(position);

        return street.Line.Points.Count(
            point => street.Road.FindClosestSample(point.GetPosition()) < sample);
    }

    private bool Exists(StreetSelection selection, StreetNetwork network) => selection.Part switch
    {
        StreetPart.Junction => selection.Index < Plan.Junctions.Length,

        // The visible network can be older than the plan while the plan is invalid.
        StreetPart.Street => selection.Index < Math.Min(Plan.Streets.Length, network.Streets.Length),
        StreetPart.Bend => selection.Index < Math.Min(Plan.Streets.Length, network.Streets.Length) &&
                           selection.Bend < Plan.Streets[selection.Index].Points.Length,
        StreetPart.Block => selection.Index < network.Blocks.Length,
        _ => true
    };

    private IEnumerable<(StreetSelection Part, StreetPoint Position)> GetPoints()
    {
        for (var i = 0; i < Plan.Junctions.Length; i++)
        {
            yield return (new StreetSelection(StreetPart.Junction, i), Plan.Junctions[i]);
        }

        for (var i = 0; i < Plan.Streets.Length; i++)
        {
            for (var j = 0; j < Plan.Streets[i].Points.Length; j++)
            {
                yield return (new StreetSelection(StreetPart.Bend, i, j), Plan.Streets[i].Points[j]);
            }
        }
    }

    /// <returns>The first street of a junction, whose widths a new one gets.</returns>
    private StreetLine GetStyle(int junction) =>
        Plan.Streets.FirstOrDefault(street => street.Start == junction || street.End == junction, Plan.Streets[0]);

    private void Press(in EditorInput input, StreetNetwork network)
    {
        var points = GetPoints().ToArray();
        var index = EditorHandles.Find([.. points.Select(point => GetHandle(point.Position))], input.Ray);
        var before = Selection;
        Selection = index >= 0 ? points[index].Part : FindArea(network);

        if (input.IsShiftPressed && before.Part == StreetPart.Junction && Selection.Part == StreetPart.Junction &&
            before != Selection)
        {
            Connect(before.Index, Selection.Index);
        }

        var isMovable = index >= 0 && Selection != new StreetSelection(StreetPart.Junction, 0);
        drag = new Drag(
            isMovable ? points[index].Position : null, Plan, input.MousePosition, input.IsShiftPressed, input.Ray);
    }

    /// <summary>Two junctions have at most one street between them.</summary>
    private void Connect(int start, int end)
    {
        var isConnected = Plan.Streets.Any(
            street => (street.Start == start && street.End == end) || (street.Start == end && street.End == start));

        if (!isConnected)
        {
            SetPlan(StreetEditing.Connect(Plan, start, end, GetStyle(start)));
        }
    }

    /// <returns>The street or block below the mouse.</returns>
    private StreetSelection FindArea(StreetNetwork network)
    {
        if (target is not { } position)
        {
            return default;
        }

        if (network.FindStreet(position) is { } street)
        {
            return new StreetSelection(StreetPart.Street, street);
        }

        var offset = position - network.Origin;

        for (var i = 0; i < network.Blocks.Length; i++)
        {
            if (network.Blocks[i].Contains(offset.X, offset.Z))
            {
                return new StreetSelection(StreetPart.Block, i);
            }
        }

        return default;
    }

    private void Move(in EditorInput input, Drag current)
    {
        if (current.Start is not { } start ||
            (!current.HasMoved && Vector2.Distance(input.MousePosition, current.StartMouse) < MinDragDistance))
        {
            return;
        }

        current.HasMoved = true;
        var offset = input.GetDragOffset(current.StartRay, GetHandle(start), current.IsVertical);
        var point = start with { X = start.X + offset.X, Y = start.Y + offset.Y, Z = start.Z + offset.Z };

        SetPlan(Selection.Part == StreetPart.Junction
            ? StreetEditing.SetJunction(current.StartPlan, Selection.Index, point)
            : StreetEditing.SetBend(current.StartPlan, Selection.Index, Selection.Bend, point));
    }

    private void SetPlan(StreetPlan plan) => history.Preview(history.Current with { Streets = plan });

    /// <param name="Start">The old position, or null if nothing moves.</param>
    /// <param name="StartPlan">The old plan.</param>
    /// <param name="StartMouse">The mouse in pixels.</param>
    /// <param name="IsVertical">Whether only the height changes.</param>
    /// <param name="StartRay">What the mouse pointed at.</param>
    private sealed record Drag(
        StreetPoint? Start,
        StreetPlan StartPlan,
        Vector2 StartMouse,
        bool IsVertical,
        MouseRay StartRay)
    {
        public bool HasMoved { get; set; }
    }
}
