using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Roadside;

namespace RacingGame.Editor;

/// <summary>
/// Places, selects, moves and turns the objects beside the road. Dragging moves an object horizontally, with Shift it
/// turns the object.
/// </summary>
internal sealed class RoadsideTool(EditHistory<TrackData> history)
{
    // Between the top of an object and its handle.
    private const float HandleDistance = 0.5f;

    // In pixels. Smaller movements are clicks.
    private const float MinDragDistance = 4f;

    private const float DegreesPerPixel = 0.5f;

    private Drag? drag;
    private WorldPosition? target;

    /// <summary>What <see cref="Insert"/> places.</summary>
    public RoadsideKind NewKind { get; set; }

    /// <summary>The index of the selected object, or null.</summary>
    public int? Selection { get; private set; }

    public bool IsDragging => drag != null;

    private RoadsideObject[] Objects => history.Current.Roadside;

    public static WorldPosition GetHandle(in StandingObject item) =>
        item.Pose.Position + Vector3.UnitY * (item.HalfSize.Y + HandleDistance);

    /// <returns>The same direction from 0 to 360°.</returns>
    public static float NormalizeDegrees(float degrees) => degrees - 360f * MathF.Floor(degrees / 360f);

    /// <param name="input">The mouse and the camera.</param>
    /// <param name="visible">The objects at their places.</param>
    /// <param name="visibleTerrain">The terrain with the road.</param>
    public void Update(in EditorInput input, StandingObject[] visible, HeightField visibleTerrain)
    {
        // Undoing may have removed the object.
        if (Selection >= Objects.Length)
        {
            Selection = null;
        }

        target = !input.IsOverWindow && input.Ray.TryHitTerrain(visibleTerrain, out var hit) ? hit : null;

        if (drag == null)
        {
            if (input.IsPressed)
            {
                Press(input, visible);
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

    public void AddMarkers(WorldPosition cameraPosition, StandingObject[] visible, List<BoxInstance> markers)
    {
        for (var i = 0; i < visible.Length; i++)
        {
            markers.Add(EditorHandles.CreateHandle(GetHandle(visible[i]), i == Selection, cameraPosition));
        }
    }

    /// <summary>Places an object below the mouse. Signs face the drivers, lanterns reach over the road.</summary>
    public void Insert(Road road)
    {
        if (target is not { } position)
        {
            return;
        }

        ref readonly var sample = ref road.Samples[road.FindClosestSample(position)];
        var front = NewKind == RoadsideKind.Lantern ? sample.Center - position : -sample.Forward;
        var yaw = NormalizeDegrees(float.RadiansToDegrees(MathF.Atan2(front.X, front.Z)));

        SetObjects([.. Objects, new RoadsideObject(NewKind, position.X, position.Z, yaw)]);
        history.Commit();
        Selection = Objects.Length - 1;
    }

    public void RemoveSelection()
    {
        if (Selection is { } index)
        {
            SetObjects([.. Objects[..index], .. Objects[(index + 1)..]]);
            history.Commit();
            Selection = null;
        }
    }

    /// <summary>Changes the selected object. Changes in a row count as one until they are committed.</summary>
    public void ChangeSelection(Func<RoadsideObject, RoadsideObject> change)
    {
        if (Selection is { } index)
        {
            SetObject(Objects, index, change(Objects[index]));
        }
    }

    private void Press(in EditorInput input, StandingObject[] visible)
    {
        var handle = EditorHandles.Find([.. visible.Select(item => GetHandle(item))], input.Ray);
        Selection = handle < 0 ? null : handle;
        drag = new Drag(
            Objects,
            handle < 0 ? default : GetHandle(visible[handle]),
            input.MousePosition,
            input.IsShiftPressed,
            input.Ray);
    }

    private void Move(in EditorInput input, Drag current)
    {
        if (Selection is not { } index ||
            (!current.HasMoved && Vector2.Distance(input.MousePosition, current.StartMouse) < MinDragDistance))
        {
            return;
        }

        current.HasMoved = true;
        var start = current.StartObjects[index];

        if (current.IsTurning)
        {
            var angle = (input.MousePosition.X - current.StartMouse.X) * DegreesPerPixel;
            SetObject(
                current.StartObjects, index, start with { YawDegrees = NormalizeDegrees(start.YawDegrees + angle) });
        }
        else if (current.StartRay.TryHitPlane(current.Handle, Vector3.UnitY, out var from) &&
                 input.Ray.TryHitPlane(current.Handle, Vector3.UnitY, out var to))
        {
            var offset = to - from;
            SetObject(current.StartObjects, index, start with { X = start.X + offset.X, Z = start.Z + offset.Z });
        }
    }

    private void SetObject(RoadsideObject[] objects, int index, RoadsideObject changed)
    {
        var result = objects.ToArray();
        result[index] = changed;
        SetObjects(result);
    }

    private void SetObjects(RoadsideObject[] objects)
    {
        history.Preview(history.Current with { Roadside = objects });
    }

    private sealed record Drag(
        RoadsideObject[] StartObjects,
        WorldPosition Handle,
        Vector2 StartMouse,
        bool IsTurning,
        MouseRay StartRay)
    {
        public bool HasMoved { get; set; }
    }
}
