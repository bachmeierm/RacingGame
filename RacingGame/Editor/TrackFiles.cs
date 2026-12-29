namespace RacingGame.Editor;

/// <summary>Where a track is stored.</summary>
/// <param name="RoadPath">The full path of the control points.</param>
/// <param name="TerrainPath">The full path of the heights.</param>
/// <param name="RoadsidePath">The full path of the objects beside the road.</param>
/// <param name="NaturePath">The full path of the plants and rocks.</param>
/// <param name="StreetsPath">The full path of the streets, or null for a track without a city.</param>
internal sealed record TrackFiles(
    string RoadPath,
    string TerrainPath,
    string RoadsidePath,
    string NaturePath,
    string? StreetsPath = null)
{
    /// <exception cref="InvalidDataException">One of the files is not valid.</exception>
    public TrackData Load() => new(
        RoadFile.Load(RoadPath),
        TerrainFile.Load(TerrainPath),
        RoadsideFile.Load(RoadsidePath),
        NatureFile.Load(NaturePath),
        StreetsPath == null ? null : StreetFile.Load(StreetsPath));

    /// <param name="track">The new contents.</param>
    /// <param name="saved">What the files contain. Unchanged files are not written.</param>
    public void Save(TrackData track, TrackData saved)
    {
        if (track.Points != saved.Points)
        {
            RoadFile.Save(RoadPath, track.Points);
        }

        if (track.Terrain != saved.Terrain)
        {
            TerrainFile.Save(TerrainPath, track.Terrain);
        }

        if (track.Roadside != saved.Roadside)
        {
            RoadsideFile.Save(RoadsidePath, track.Roadside);
        }

        if (track.Nature != saved.Nature)
        {
            NatureFile.Save(NaturePath, track.Nature);
        }

        if (StreetsPath != null && track.Streets != null && track.Streets != saved.Streets)
        {
            StreetFile.Save(StreetsPath, track.Streets);
        }
    }
}
