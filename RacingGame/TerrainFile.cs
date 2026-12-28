using System.Runtime.InteropServices;
using RacingGame.Simulation.Physics;

namespace RacingGame;

/// <summary>Stores a height field as binary data, because JSON would be too large.</summary>
/// <remarks>
/// The file is little endian: signature, version, columns and rows as <see cref="int"/>, spacing as
/// <see cref="float"/>, the X and Z position of the first height as <see cref="double"/> and the heights as
/// <see cref="float"/>.
/// </remarks>
internal static class TerrainFile
{
    // "NSTR" as text.
    private const int Signature = 0x5254534E;
    private const int Version = 1;
    private const int HeaderSize = 36;

    /// <param name="path">The full path of the file.</param>
    /// <exception cref="InvalidDataException">The file does not contain a valid height field.</exception>
    public static HeightField Load(string path)
    {
        using var stream = File.OpenRead(path);
        using var reader = new BinaryReader(stream);

        if (stream.Length < HeaderSize || reader.ReadInt32() != Signature)
        {
            throw new InvalidDataException($"{path} is not a terrain file.");
        }

        var version = reader.ReadInt32();

        if (version != Version)
        {
            throw new InvalidDataException($"{path} has version {version}, but only {Version} is supported.");
        }

        var columns = reader.ReadInt32();
        var rows = reader.ReadInt32();
        var spacing = reader.ReadSingle();

        if (spacing != HeightField.Spacing)
        {
            throw new InvalidDataException($"{path} has a spacing of {spacing} m instead of {HeightField.Spacing} m.");
        }

        var originX = reader.ReadDouble();
        var originZ = reader.ReadDouble();

        // Checked before allocating, because a damaged header could ask for any amount of memory.
        if (columns < 0 || rows < 0 || stream.Length - HeaderSize != (long)columns * rows * sizeof(float))
        {
            throw new InvalidDataException($"{path} does not contain {columns} x {rows} heights.");
        }

        var heights = new float[columns * rows];
        stream.ReadExactly(MemoryMarshal.AsBytes(heights.AsSpan()));

        try
        {
            return new HeightField(originX, originZ, columns, rows, heights);
        }
        catch (ArgumentException exception)
        {
            throw new InvalidDataException($"{path}: {exception.Message}", exception);
        }
    }

    public static void Save(string path, HeightField terrain)
    {
        // Replaces the file in one step, so an error while writing does not destroy the old one.
        var temporaryPath = path + ".tmp";

        using (var writer = new BinaryWriter(File.Create(temporaryPath)))
        {
            writer.Write(Signature);
            writer.Write(Version);
            writer.Write(terrain.Columns);
            writer.Write(terrain.Rows);
            writer.Write(HeightField.Spacing);
            writer.Write(terrain.Origin.X);
            writer.Write(terrain.Origin.Z);
            writer.Write(MemoryMarshal.AsBytes(terrain.Heights));
        }

        File.Move(temporaryPath, path, overwrite: true);
    }
}
