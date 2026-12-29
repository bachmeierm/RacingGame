using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Roads;

namespace RacingGame.Editor;

/// <summary>
/// Selects and moves the control points of the road. Dragging moves the selected points horizontally, with Shift only
/// up and down. A click with Shift selects everything up to the point.
/// </summary>
internal sealed class RoadTool(EditHistory<TrackData> history)
{
    // Handles float above the road. They grow with the distance to stay visible.
    private const float HandleHeight = 1.5f;
    private const float MinHandleSize = 0.35f;
    private const float HandleSizePerMeter = 0.007f;

    // Makes it easier to hit a handle.
    private const float PickSizeFactor = 1.8f;

    // In pixels. Smaller movements are clicks.
    private const float MinDragDistance = 4f;

    private static readonly Vector3 HandleColor = new(0.8f, 0.8f, 0.8f);
    // Makes the markers visible at night.
    public const float MarkerGlow = 0.3f;

    private static readonly Vector3 SelectedColor = new(1f, 0.3f, 0.02f);

    private Drag? drag;

    public PointSelection Selection { get; set; }

    public bool IsDragging => drag != null;

    public void Update(in EditorInput input)
    {
        Selection = Selection.Limit(history.Current.Points.Length);

        if (drag == null)
        {
            if (input.IsPressed)
            {
                Press(input);
            }
        }
        else if (input.IsPressed)
        {
            Move(input, drag);
        }
        else
        {
            Release(drag);
            drag = null;
        }
    }

    public void AddMarkers(WorldPosition cameraPosition, List<BoxInstance> markers)
    {
        var points = history.Current.Points;

        for (var i = 0; i < points.Length; i++)
        {
            var offset = GetHandle(points[i]) - cameraPosition;
            var color = Selection.Contains(i) ? SelectedColor : HandleColor;
            var size = new Vector3(GetHandleSize(offset));
            markers.Add(new BoxInstance(offset, Quaternion.Identity, size, color) with
            {
                Emission = color * MarkerGlow
            });
        }
    }

    public static WorldPosition GetHandle(in RoadPoint point) =>
        point.GetPosition() + new Vector3(0f, HandleHeight, 0f);

    private static float GetHandleSize(Vector3 offset) =>
        MathF.Max(MinHandleSize, offset.Length() * HandleSizePerMeter);

    /// <returns>The closest handle below the mouse, or -1.</returns>
    private int FindHandle(in MouseRay ray)
    {
        var points = history.Current.Points;
        var result = -1;
        var closest = float.PositiveInfinity;

        for (var i = 0; i < points.Length; i++)
        {
            var offset = GetHandle(points[i]) - ray.Origin;
            var along = Vector3.Dot(offset, ray.Direction);
            var beside = (offset - ray.Direction * along).Length();

            if (along > 0f && along < closest && beside < GetHandleSize(offset) * PickSizeFactor)
            {
                result = i;
                closest = along;
            }
        }

        return result;
    }

    private void Press(in EditorInput input)
    {
        var handle = FindHandle(input.Ray);
        var before = Selection;

        if (handle < 0)
        {
            Selection = default;
        }
        else if (!Selection.Contains(handle) && !input.IsShiftPressed)
        {
            Selection = new PointSelection(handle, 1);
        }

        drag = new Drag(handle, before, history.Current, input.MousePosition, input.IsShiftPressed, input.Ray);
    }

    private void Move(in EditorInput input, Drag current)
    {
        if (current.Handle < 0 ||
            (!current.HasMoved && Vector2.Distance(input.MousePosition, current.StartMouse) < MinDragDistance))
        {
            return;
        }

        current.HasMoved = true;

        // Dragging with Shift must not select anything in between.
        if (!Selection.Contains(current.Handle))
        {
            Selection = new PointSelection(current.Handle, 1);
        }

        var handle = GetHandle(current.StartTrack.Points[current.Handle]);
        var normal = current.IsVertical ? GetFacingNormal(input) : Vector3.UnitY;

        if (!current.StartRay.TryHitPlane(handle, normal, out var start) ||
            !input.Ray.TryHitPlane(handle, normal, out var end))
        {
            return;
        }

        var offset = end - start;
        offset = current.IsVertical ? new Vector3(0f, offset.Y, 0f) : offset with { Y = 0f };

        history.Preview(current.StartTrack with
        {
            Points = RoadEditing.Move(current.StartTrack.Points, Selection, offset)
        });
    }

    private void Release(Drag current)
    {
        if (current.HasMoved)
        {
            history.Commit();
        }
        else if (current.Handle >= 0)
        {
            Selection = current.IsVertical
                ? current.StartSelection.ExtendTo(current.Handle)
                : new PointSelection(current.Handle, 1);
        }
    }

    /// <returns>The normal of the upright plane that faces the camera.</returns>
    private static Vector3 GetFacingNormal(in EditorInput input)
    {
        var right = Vector3.Transform(Vector3.UnitX, input.Camera.Orientation);
        return Vector3.Normalize(Vector3.Cross(right, Vector3.UnitY));
    }

    private sealed record Drag(
        int Handle,
        PointSelection StartSelection,
        TrackData StartTrack,
        Vector2 StartMouse,
        bool IsVertical,
        MouseRay StartRay)
    {
        public bool HasMoved { get; set; }
    }
}
