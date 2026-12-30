using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Buildings;
using RacingGame.Simulation.Nature;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Roadside;
using RacingGame.Simulation.Streets;

namespace RacingGame.Editor;

internal enum EditorMode
{
    Road,
    Terrain,
    Roadside,
    Nature,
    Streets
}

/// <summary>
/// Edits the road, the terrain, the roadside, nature and the streets and shows every change immediately.
/// May allocate while it is open.
/// </summary>
internal sealed class TrackEditor
{
    private readonly TrackFiles files;
    private readonly SceneMeshes meshes;
    private readonly NatureView natureView;
    private readonly BuildingSettings buildingSettings;
    private readonly EditHistory<TrackData> history;
    private readonly RoadTool roadTool;
    private readonly List<BoxInstance> markers = [];

    private TrackData shown;
    private TrackData? discardWarning;
    private RoadClearance clearance;
    private PlacedNature[] cityPlants = [];
    private StandingObject[] streetObjects = [];
    private string roadError = "";
    private string streetError = "";

    /// <param name="files">Where the track is stored.</param>
    /// <param name="track">The contents of the files.</param>
    /// <param name="meshes">Shows the road and the terrain.</param>
    /// <param name="natureView">Shows the plants and rocks.</param>
    /// <param name="buildingSettings">How buildings fill the blocks of the city.</param>
    public TrackEditor(
        TrackFiles files,
        TrackData track,
        SceneMeshes meshes,
        NatureView natureView,
        BuildingSettings buildingSettings)
    {
        this.buildingSettings = buildingSettings;
        this.files = files;
        this.meshes = meshes;
        this.natureView = natureView;
        history = new EditHistory<TrackData>(track);
        roadTool = new RoadTool(history);
        TerrainPaint = new TerrainPaint(history);
        RoadsideTool = new RoadsideTool(history);
        NaturePaint = new NaturePaint(history);
        StreetTool = new StreetTool(history);

        shown = track;
        Road = new Road(track.Points);
        Streets = track.Streets == null ? null : new StreetNetwork(track.Streets);
        Terrain = TerrainFitting.Fit(track.Terrain, Road, Streets);
        Roadside = StandingObject.Place(track.Roadside, Road, Terrain);
        clearance = new RoadClearance(Road, Terrain, Streets);
        meshes.ShowRoad(Road);
        meshes.ShowTerrain(Terrain);
        ShowStructures(track.Terrain);

        if (Streets != null)
        {
            meshes.ShowStreets(Streets);
            ShowBuildings(Streets, track.Streets!);
        }

        StandingObjects = [.. Roadside, .. streetObjects];
        Nature = [.. PlacedNature.Place(track.Nature, clearance, Terrain), .. cityPlants];
        natureView.Show(Nature);
    }

    public EditorMode Mode { get; set; }

    /// <summary>The last valid road.</summary>
    public Road Road { get; private set; }

    /// <summary>The last valid streets of the city, or null without one.</summary>
    public StreetNetwork? Streets { get; private set; }

    /// <summary>The buildings in the blocks of the city. Every change creates a new array.</summary>
    public Building[] Buildings { get; private set; } = [];

    /// <summary>The terrain with road and streets cut into it.</summary>
    public HeightField Terrain { get; private set; }

    /// <summary>The solid parts of bridges and tunnels that do not belong to a road.</summary>
    public RoadStructures Structures { get; private set; } = RoadStructures.None;

    /// <summary>What stands beside the visible road.</summary>
    public StandingObject[] Roadside { get; private set; }

    /// <summary>
    /// <see cref="Roadside"/> and what stands on the sidewalks of the city, which follows from its streets. Every change
    /// creates a new array.
    /// </summary>
    public StandingObject[] StandingObjects { get; private set; }

    /// <summary>The plants and rocks on the visible terrain and between the buildings.</summary>
    public PlacedNature[] Nature { get; private set; }

    public TerrainPaint TerrainPaint { get; }

    public RoadsideTool RoadsideTool { get; }

    public NaturePaint NaturePaint { get; }

    /// <summary>Only useful with <see cref="Streets"/>.</summary>
    public StreetTool StreetTool { get; }

    public RoadPoint[] Points => history.Current.Points;

    public RoadsideObject[] Objects => history.Current.Roadside;

    /// <summary>The plan of the streets, or null without a city.</summary>
    public StreetPlan? StreetPlan => history.Current.Streets;

    public PointSelection Selection => roadTool.Selection;

    /// <summary>False while the points do not form a road that can be driven.</summary>
    public bool IsRoadValid => roadError.Length == 0;

    /// <summary>False while something cannot be driven and therefore not be saved.</summary>
    public bool IsValid => IsRoadValid && streetError.Length == 0;

    /// <summary>What went wrong, or empty.</summary>
    public string Message => !IsRoadValid ? roadError : streetError.Length > 0 ? streetError : FileMessage;

    public bool HasUnsavedChanges => history.HasUnsavedChanges;

    public bool CanUndo => history.CanUndo;

    public bool CanRedo => history.CanRedo;

    private bool IsBusy =>
        roadTool.IsDragging || TerrainPaint.IsPainting || RoadsideTool.IsDragging || NaturePaint.IsPainting ||
        StreetTool.IsDragging;

    private string FileMessage { get; set; } = "";

    public void Update(in EditorInput input, float deltaTime)
    {
        switch (Mode)
        {
            case EditorMode.Road:
                roadTool.Update(input);
                break;

            case EditorMode.Terrain:
                TerrainPaint.Update(input, Terrain, deltaTime);
                break;

            case EditorMode.Roadside:
                RoadsideTool.Update(input, Roadside, Terrain);
                break;

            case EditorMode.Nature:
                NaturePaint.Update(input, Terrain, clearance);
                break;

            case EditorMode.Streets when Streets != null:
                StreetTool.Update(input, Streets, Terrain);
                break;
        }

        ShowChanges();
    }

    /// <returns>The handles or the brush relative to the camera. Only valid until the next call.</returns>
    public List<BoxInstance> CreateMarkers(WorldPosition cameraPosition)
    {
        markers.Clear();

        switch (Mode)
        {
            case EditorMode.Road:
                roadTool.AddMarkers(cameraPosition, markers);
                break;

            case EditorMode.Terrain:
                TerrainPaint.AddMarkers(cameraPosition, Terrain, markers);
                break;

            case EditorMode.Roadside:
                RoadsideTool.AddMarkers(cameraPosition, Roadside, markers);
                break;

            case EditorMode.Nature:
                NaturePaint.AddMarkers(cameraPosition, Terrain, markers);
                break;

            case EditorMode.Streets when Streets != null:
                StreetTool.AddMarkers(cameraPosition, Streets, markers);
                break;
        }

        return markers;
    }

    /// <summary>Changes all selected points. Changes in a row count as one until <see cref="FinishChange"/>.</summary>
    public void ChangeSelection(Func<RoadPoint, RoadPoint> change) =>
        PreviewPoints(RoadEditing.Change(Points, Selection.Limit(Points.Length), change));

    /// <summary>Makes the last changes from a window one step that can be undone.</summary>
    public void FinishChange()
    {
        if (!IsBusy)
        {
            history.Commit();
        }
    }

    /// <summary>
    /// Adds a point behind the selected ones, or an object or a street below the mouse, depending on the mode.
    /// </summary>
    public void Insert()
    {
        // The new point lies on the visible road, which an invalid road does not have.
        ShowChanges();

        if (IsBusy)
        {
            return;
        }

        if (Mode == EditorMode.Road)
        {
            InsertPoint();
        }
        else if (Mode == EditorMode.Roadside)
        {
            RoadsideTool.Insert(Road);
        }
        else if (Mode == EditorMode.Streets && Streets != null)
        {
            StreetTool.Insert(Streets);
        }
    }

    /// <summary>Removes the selected points, object or street, depending on the mode.</summary>
    public void RemoveSelection()
    {
        if (IsBusy)
        {
            return;
        }

        if (Mode == EditorMode.Road)
        {
            RemovePoints();
        }
        else if (Mode == EditorMode.Roadside)
        {
            RoadsideTool.RemoveSelection();
        }
        else if (Mode == EditorMode.Streets && Streets != null)
        {
            StreetTool.RemoveSelection();
        }
    }

    public void Undo()
    {
        if (!IsBusy)
        {
            history.Undo();
        }
    }

    public void Redo()
    {
        if (!IsBusy)
        {
            history.Redo();
        }
    }

    public void Save()
    {
        ShowChanges();

        // The game could not load an invalid track anymore.
        if (IsBusy || !IsValid)
        {
            return;
        }

        try
        {
            files.Save(history.Current, history.Saved);
            history.MarkSaved();
            FileMessage = "";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            FileMessage = exception.Message;
        }
    }

    /// <summary>Shows a problem until the next one or until saving.</summary>
    public void Report(string message)
    {
        FileMessage = message;
    }

    /// <returns>True if everything is saved or if the user was already warned about these changes.</returns>
    public bool ConfirmsClosing()
    {
        if (!HasUnsavedChanges || ReferenceEquals(discardWarning, history.Current))
        {
            return true;
        }

        discardWarning = history.Current;
        Report("There are unsaved changes. Save them with Ctrl+S or close the window again to discard them.");

        return false;
    }

    private void InsertPoint()
    {
        if (Selection.IsEmpty || !IsRoadValid)
        {
            return;
        }

        var index = Selection.Last;
        PreviewPoints(RoadEditing.InsertAfter(Points, Road, index));
        history.Commit();
        roadTool.Selection = new PointSelection(index + 1, 1);
    }

    private void RemovePoints()
    {
        if (Selection.IsEmpty)
        {
            return;
        }

        PreviewPoints(RoadEditing.Remove(Points, Selection));
        history.Commit();
        roadTool.Selection = default;
    }

    private void PreviewPoints(RoadPoint[] points)
    {
        history.Preview(history.Current.WithPoints(points));
    }

    /// <param name="ground">The terrain without roads.</param>
    private void ShowStructures(HeightField ground)
    {
        Road[] roads = [Road, .. Streets?.Roads ?? []];
        var cover = TunnelCover.Create(ground, Terrain, roads);
        Structures = new RoadStructures(cover?.CreateCollision(ground), BridgePillars.Create(roads, Terrain));
        meshes.ShowTunnelCover(cover, ground);
    }

    /// <summary>Shows the buildings and creates the plants and all other things between them.</summary>
    private void ShowBuildings(StreetNetwork network, StreetPlan plan)
    {
        var blocks = BuildingPlanner.Place(network, plan.Blocks, Terrain, buildingSettings);
        Buildings = [.. blocks.SelectMany(buildings => buildings)];
        var workshop = Workshop.Find(Buildings);
        var lamps = Array.FindAll(
            [.. StreetLampPlanner.Place(network), .. TrafficLightPlanner.Place(network)],
            item => !IsInDriveway(item.Pose.Position));
        cityPlants = Array.FindAll(
            PlantingPlanner.Place(network, plan.Blocks, blocks, Terrain, lamps),
            plant => !IsInDriveway(plant.Position));
        var props = StreetPropPlanner.Place(network, plan.Blocks, lamps, cityPlants, blocks[^1]);
        streetObjects =
        [
            .. lamps,
            .. props.Where(item => !IsInDriveway(item.Pose.Position)),
            .. TunnelLampPlanner.Place([Road, .. network.Roads]),
            .. ShortcutGatePlanner.Place(network)
        ];
        meshes.ShowBuildings(blocks);

        bool IsInDriveway(WorldPosition position) => workshop?.IsInDriveway(position) == true;
    }

    private void ShowChanges()
    {
        var current = history.Current;

        if (ReferenceEquals(current, shown))
        {
            return;
        }

        if (current.Points != shown.Points)
        {
            try
            {
                Road = new Road(current.Points);
                roadError = "";
                meshes.ShowRoad(Road);
            }
            catch (ArgumentException exception)
            {
                // Keeps showing the last valid road.
                roadError = exception.Message;
            }
        }

        if (current.Streets != null && current.Streets != shown.Streets)
        {
            try
            {
                Streets = new StreetNetwork(current.Streets);
                streetError = "";
                meshes.ShowStreets(Streets);
            }
            catch (ArgumentException exception)
            {
                // Keeps showing the last valid streets.
                streetError = exception.Message;
            }
        }

        var hasNewGround = current.Points != shown.Points || current.Terrain != shown.Terrain ||
            current.Streets != shown.Streets;

        if (hasNewGround)
        {
            Terrain = TerrainFitting.Fit(current.Terrain, Road, Streets);
            clearance = new RoadClearance(Road, Terrain, Streets);
            meshes.ShowTerrain(Terrain);
            ShowStructures(current.Terrain);

            // The blocks of an invalid plan do not fit to the visible streets.
            if (Streets != null && streetError.Length == 0)
            {
                ShowBuildings(Streets, current.Streets!);
            }
        }

        if (hasNewGround || current.Nature != shown.Nature)
        {
            Nature = [.. PlacedNature.Place(current.Nature, clearance, Terrain), .. cityPlants];
            natureView.Show(Nature);
        }

        Roadside = StandingObject.Place(current.Roadside, Road, Terrain);
        StandingObjects = [.. Roadside, .. streetObjects];
        shown = current;
    }
}
