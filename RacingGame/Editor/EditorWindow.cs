using System.Numerics;
using ImGuiNET;
using RacingGame.Simulation.Nature;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Roadside;
using RacingGame.Simulation.Streets;

namespace RacingGame.Editor;

/// <summary>Shows the tools of the editor and the values of what is selected.</summary>
internal sealed class EditorWindow(TrackEditor editor)
{
    private const float MaxCoordinate = 100_000f;
    private const uint MaxNameLength = 40;

    private static readonly Vector2 Position = new(16f, 16f);
    private static readonly Vector2 Size = new(330f, 600f);
    private static readonly Vector4 ErrorColor = new(1f, 0.4f, 0.3f, 1f);
    private static readonly string[] ShoulderNames = Enum.GetNames<RoadShoulder>();
    private static readonly string[] BarrierNames = Enum.GetNames<RoadBarrier>();
    private static readonly string[] StructureNames = ["Ground", "Bridge", "Tunnel"];
    private static readonly string[] KindNames = ["Curve sign, left", "Curve sign, right", "Warning board", "Lantern"];
    private static readonly string[] NatureNames = ["Pine", "Dead tree", "Bush", "Rock"];
    private static readonly string[] BlockNames = ["Empty", .. Enum.GetNames<BlockStyle>()];

    /// <param name="scale">Enlarges the window on displays with a high resolution.</param>
    public void Draw(float scale)
    {
        ImGui.SetNextWindowPos(Position * scale, ImGuiCond.FirstUseEver);
        ImGui.SetNextWindowSize(Size * scale, ImGuiCond.FirstUseEver);

        // The part after ### identifies the window, so the marker for changes does not move it.
        if (ImGui.Begin($"Editor{(editor.HasUnsavedChanges ? " *" : "")}###Editor"))
        {
            DrawFileButtons();
            DrawModes();
        }

        ImGui.End();

        if (!ImGui.IsAnyItemActive())
        {
            editor.FinishChange();
        }
    }

    private void DrawFileButtons()
    {
        DrawButton("Save", editor.HasUnsavedChanges && editor.IsValid, editor.Save);
        ImGui.SameLine();
        DrawButton("Undo", editor.CanUndo, editor.Undo);
        ImGui.SameLine();
        DrawButton("Redo", editor.CanRedo, editor.Redo);

        ImGui.TextWrapped(
            "Test drive: F3. Camera: WASD, Q/E, Shift, right mouse button. Shortcuts: Ctrl+S, Ctrl+Z, Ctrl+Y");

        if (editor.Message.Length > 0)
        {
            ImGui.PushStyleColor(ImGuiCol.Text, ErrorColor);
            ImGui.PushTextWrapPos();
            ImGui.TextUnformatted(editor.Message);
            ImGui.PopTextWrapPos();
            ImGui.PopStyleColor();
        }
    }

    private void DrawModes()
    {
        if (!ImGui.BeginTabBar("Modes"))
        {
            return;
        }

        if (ImGui.BeginTabItem("Road"))
        {
            editor.Mode = EditorMode.Road;
            DrawRoad();
            ImGui.EndTabItem();
        }

        if (ImGui.BeginTabItem("Terrain"))
        {
            editor.Mode = EditorMode.Terrain;
            DrawTerrain();
            ImGui.EndTabItem();
        }

        if (ImGui.BeginTabItem("Roadside"))
        {
            editor.Mode = EditorMode.Roadside;
            DrawRoadside();
            ImGui.EndTabItem();
        }

        if (ImGui.BeginTabItem("Nature"))
        {
            editor.Mode = EditorMode.Nature;
            DrawNature();
            ImGui.EndTabItem();
        }

        if (editor is { Streets: { } network, StreetPlan: { } plan } && ImGui.BeginTabItem("Streets"))
        {
            editor.Mode = EditorMode.Streets;
            DrawStreets(network, plan);
            ImGui.EndTabItem();
        }

        ImGui.EndTabBar();
    }

    private void DrawTerrain()
    {
        var paint = editor.TerrainPaint;
        ImGui.TextWrapped("Hold the left mouse button to shape the terrain. Beside the road it follows the road.");

        foreach (var tool in Enum.GetValues<TerrainTool>())
        {
            if (ImGui.RadioButton(tool.ToString(), paint.Tool == tool))
            {
                paint.Tool = tool;
            }

            ImGui.SameLine();
        }

        ImGui.NewLine();
        paint.Radius = DrawSlider("Radius", paint.Radius, 3f, 80f, "%.0f m", out _);
        paint.Strength = DrawSlider("Strength", paint.Strength, 0.5f, 30f, "%.1f m/s", out _);
    }

    private void DrawRoadside()
    {
        var tool = editor.RoadsideTool;
        ImGui.TextWrapped("Ins: place an object below the mouse. Drag: move. Shift+drag: turn.");
        ImGui.PushItemWidth(ImGui.GetContentRegionAvail().X * 0.55f);

        var newKind = (int)tool.NewKind;

        if (ImGui.Combo("New object", ref newKind, KindNames, KindNames.Length))
        {
            tool.NewKind = (RoadsideKind)newKind;
        }

        ImGui.Separator();
        DrawButton("Remove (Del)", tool.Selection != null, editor.RemoveSelection);

        // The button may have removed the object.
        if (tool.Selection is { } index)
        {
            DrawObject(tool, editor.Objects[index]);
        }
        else
        {
            ImGui.TextWrapped("Click the cube above an object to change it.");
        }

        ImGui.PopItemWidth();
    }

    private void DrawNature()
    {
        var paint = editor.NaturePaint;
        ImGui.TextWrapped(
            "Hold the left mouse button to plant or erase. With Shift it always erases. The road stays free.");

        for (var i = 0; i < NatureNames.Length; i++)
        {
            if (ImGui.RadioButton(NatureNames[i], !paint.IsErasing && paint.Kind == (NatureKind)i))
            {
                paint.Kind = (NatureKind)i;
                paint.IsErasing = false;
            }
        }

        if (ImGui.RadioButton("Erase everything", paint.IsErasing))
        {
            paint.IsErasing = true;
        }

        ImGui.Separator();
        paint.Radius = DrawSlider("Radius", paint.Radius, 1f, 60f, "%.0f m", out _);
        ImGui.BeginDisabled(paint.IsErasing);
        paint.Distance = DrawSlider("Distance", paint.Distance, 1f, 30f, "%.1f m", out _);
        paint.Size = DrawSlider("Size", paint.Size, 0.3f, 3f, "%.1f", out _);
        ImGui.EndDisabled();
        ImGui.Text($"{editor.Nature.Length} plants and rocks");
    }

    private void DrawStreets(StreetNetwork network, StreetPlan plan)
    {
        var tool = editor.StreetTool;
        ImGui.TextWrapped(
            "Click: select a cube, a street or a block. Drag: move. Shift+drag: height. " +
            "Shift+click: connect two junctions. Ins: new junction or bend below the mouse.");
        ImGui.Text($"{plan.Junctions.Length} junctions, {plan.Streets.Length} streets, {network.Blocks.Length} blocks");
        ImGui.Separator();
        DrawButton("Remove (Del)", tool.CanRemove, editor.RemoveSelection);
        ImGui.SameLine();
        DrawButton("Make junction", tool.Selection.Part == StreetPart.Bend, tool.SplitStreet);

        // The buttons may have changed the plan, and the visible network follows in the next frame.
        var selection = tool.Selection;
        plan = editor.StreetPlan!;
        ImGui.PushItemWidth(ImGui.GetContentRegionAvail().X * 0.55f);

        if (selection.Part is StreetPart.Street or StreetPart.Bend && selection.Index < plan.Streets.Length)
        {
            var street = plan.Streets[selection.Index];
            DrawStreet(tool, street);

            if (selection.Part == StreetPart.Bend && selection.Bend < street.Points.Length &&
                street.Points[selection.Bend].Country is { } country &&
                TryChangeStructure(country.Structure, out var structure))
            {
                tool.ChangeBend(old => old with { Country = country with { Structure = structure } });
            }
        }
        else if (selection.Part == StreetPart.Block && selection.Index < network.Blocks.Length)
        {
            DrawBlock(tool, network, plan);
        }

        ImGui.PopItemWidth();
    }

    private static void DrawStreet(StreetTool tool, StreetLine street)
    {
        ImGui.Text($"Street from junction {street.Start} to {street.End}");
        var name = street.Name;

        if (ImGui.InputText("Name (Enter)", ref name, MaxNameLength, ImGuiInputTextFlags.EnterReturnsTrue))
        {
            tool.RenameStreet(name.Trim());
        }

        var width = DrawSlider(
            "Width", street.Width, StreetNetwork.MinWidth, StreetNetwork.MaxWidth, "%.1f m", out var hasChanged);

        if (hasChanged)
        {
            tool.ChangeStreet(old => old with { Width = width });
        }

        var sidewalk = DrawSlider(
            "Sidewalks",
            street.SidewalkWidth,
            StreetNetwork.MinSidewalkWidth,
            StreetNetwork.MaxSidewalkWidth,
            "%.1f m",
            out hasChanged);

        if (hasChanged)
        {
            tool.ChangeStreet(old => old with { SidewalkWidth = sidewalk });
        }
    }

    private static void DrawBlock(StreetTool tool, StreetNetwork network, StreetPlan plan)
    {
        var point = network.Blocks[tool.Selection.Index].Point;

        var current = point is { } index && index < plan.Blocks.Length ? plan.Blocks[index] : (BlockPoint?)null;

        // The first name stands for a block without a style.
        var style = current is { } block ? (int)block.Style + 1 : 0;

        if (ImGui.Combo("Block", ref style, BlockNames, BlockNames.Length))
        {
            tool.SetBlockStyle(network, style == 0 ? null : (BlockStyle)(style - 1));
        }

        if (current is { Style: BlockStyle.University } university)
        {
            var isOpen = university.IsOpen;

            if (ImGui.Checkbox("Park", ref isOpen))
            {
                tool.SetBlock(network, university with { IsOpen = isOpen });
            }
        }
    }

    private static void DrawObject(RoadsideTool tool, RoadsideObject item)
    {
        var kind = (int)item.Kind;

        if (ImGui.Combo("Kind", ref kind, KindNames, KindNames.Length))
        {
            tool.ChangeSelection(old => old with { Kind = (RoadsideKind)kind });
        }

        var yaw = DrawSlider(
            "Direction", RoadsideTool.NormalizeDegrees(item.YawDegrees), 0f, 360f, "%.0f°", out var hasChanged);

        if (hasChanged)
        {
            tool.ChangeSelection(old => old with { YawDegrees = yaw });
        }
    }

    private void DrawRoad()
    {
        ImGui.TextWrapped("Drag: move. Shift+drag: height. Shift+click: select up to a point.");
        ImGui.Text($"Length {editor.Road.Samples[^1].Distance:F0} m, {editor.Points.Length} points");

        var selection = editor.Selection.Limit(editor.Points.Length);

        if (selection.IsEmpty)
        {
            ImGui.Text("Click a point to change it.");
            return;
        }

        DrawButton("Add behind (Ins)", editor.IsRoadValid, editor.Insert);
        ImGui.SameLine();
        DrawButton("Remove (Del)", editor.Points.Length - selection.Count >= 2, editor.RemoveSelection);
        ImGui.Separator();

        // The buttons may have changed the points.
        selection = editor.Selection.Limit(editor.Points.Length);

        if (!selection.IsEmpty)
        {
            DrawPoints(selection);
        }
    }

    /// <summary>Shows the values of the first selected point. A change applies to all of them.</summary>
    private void DrawPoints(PointSelection selection)
    {
        var point = editor.Points[selection.First];

        ImGui.Text(selection.Count == 1
            ? $"Point {selection.First}"
            : $"Points {selection.First} to {selection.Last}, showing {selection.First}");

        if (selection.First < editor.Points.Length - 1)
        {
            var gradient = GetGradient(point, editor.Points[selection.First + 1]);

            // The other methods would read the percent sign as part of a format.
            ImGui.TextUnformatted($"Gradient to the next point: {gradient:F1} %");
        }

        ImGui.PushItemWidth(ImGui.GetContentRegionAvail().X * 0.55f);

        if (selection.Count == 1)
        {
            DrawPosition(point);
        }

        var width = DrawSlider("Width", point.Width, Road.MinWidth, Road.MaxWidth, "%.1f m", out var hasChanged);

        if (hasChanged)
        {
            editor.ChangeSelection(old => old with { Width = width });
        }

        var bank = DrawSlider(
            "Banking", point.BankDegrees, -Road.MaxBankDegrees, Road.MaxBankDegrees, "%.1f°", out hasChanged);

        if (hasChanged)
        {
            editor.ChangeSelection(old => old with { BankDegrees = bank });
        }

        if (TryChangeStructure(point.Structure, out var structure))
        {
            editor.ChangeSelection(old => old with { Structure = structure });
        }

        DrawSide("Left", point.Left, change => editor.ChangeSelection(old => old with { Left = change(old.Left) }));
        DrawSide("Right", point.Right, change => editor.ChangeSelection(old => old with { Right = change(old.Right) }));

        ImGui.PopItemWidth();
    }

    private void DrawPosition(RoadPoint point)
    {
        if (DrawCoordinate("X", point.X, out var x))
        {
            editor.ChangeSelection(old => old with { X = x });
        }

        if (DrawCoordinate("Y (height)", point.Y, out var y))
        {
            editor.ChangeSelection(old => old with { Y = y });
        }

        if (DrawCoordinate("Z", point.Z, out var z))
        {
            editor.ChangeSelection(old => old with { Z = z });
        }
    }

    private static void DrawSide(string title, RoadSide side, Action<Func<RoadSide, RoadSide>> change)
    {
        ImGui.SeparatorText(title);
        ImGui.PushID(title);

        var shoulder = (int)side.Shoulder;

        if (ImGui.Combo("Shoulder", ref shoulder, ShoulderNames, ShoulderNames.Length))
        {
            change(old => old with { Shoulder = (RoadShoulder)shoulder });
        }

        var shoulderWidth = DrawSlider(
            "Shoulder width", side.ShoulderWidth, 0f, Road.MaxShoulderWidth, "%.1f m", out var hasChanged);

        if (hasChanged)
        {
            change(old => old with { ShoulderWidth = shoulderWidth });
        }

        var barrier = (int)side.Barrier;

        if (ImGui.Combo("Barrier", ref barrier, BarrierNames, BarrierNames.Length))
        {
            change(old => old with { Barrier = (RoadBarrier)barrier });
        }

        var slope = DrawSlider(
            "Slope width", side.SlopeWidth, Road.MinSlopeWidth, Road.MaxSlopeWidth, "%.0f m", out hasChanged);

        if (hasChanged)
        {
            change(old => old with { SlopeWidth = slope });
        }

        ImGui.PopID();
    }

    private static void DrawButton(string label, bool isEnabled, Action onClick)
    {
        ImGui.BeginDisabled(!isEnabled);

        if (ImGui.Button(label))
        {
            onClick();
        }

        ImGui.EndDisabled();
    }

    private static float DrawSlider(
        string label,
        float value,
        float minimum,
        float maximum,
        string format,
        out bool hasChanged)
    {
        hasChanged = ImGui.SliderFloat(label, ref value, minimum, maximum, format, ImGuiSliderFlags.AlwaysClamp);
        return value;
    }

    /// <returns>True if another one was chosen for the road up to the next point.</returns>
    private static bool TryChangeStructure(RoadStructure current, out RoadStructure changed)
    {
        var index = (int)current;
        var hasChanged = ImGui.Combo("Up to next point", ref index, StructureNames, StructureNames.Length);
        changed = (RoadStructure)index;

        return hasChanged;
    }

    /// <returns>True while a new value is typed.</returns>
    private static bool DrawCoordinate(string label, double value, out double changed)
    {
        changed = value;
        var hasChanged = ImGui.InputDouble(label, ref changed, step: 0, step_fast: 0, "%.2f");
        changed = Math.Clamp(changed, -MaxCoordinate, MaxCoordinate);

        return hasChanged && !double.IsNaN(changed);
    }

    /// <returns>The climb in percent, negative downhill.</returns>
    private static double GetGradient(RoadPoint start, RoadPoint end)
    {
        var (x, z) = (end.X - start.X, end.Z - start.Z);
        return 100 * (end.Y - start.Y) / Math.Max(Math.Sqrt(x * x + z * z), 0.01);
    }
}
