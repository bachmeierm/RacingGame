using RacingGame.Simulation.Nature;

namespace RacingGame;

/// <summary>Stores the plants and rocks of a track as binary data, because there are thousands of them.</summary>
/// <remarks>
/// The file is little endian: signature, version and number of objects as <see cref="int"/>, then for each object its
/// kind as <see cref="int"/> and its position, rotation and size as <see cref="float"/>.
/// </remarks>
internal static class NatureFile
{
    // "NSNA" as text.
    private const int Signature = 0x414E534E;
    private const int Version = 1;
    private const int HeaderSize = 12;
    private const int ObjectSize = 20;

    /// <param name="path">The full path of the file.</param>
    /// <exception cref="InvalidDataException">The file does not contain valid objects.</exception>
    public static NatureObject[] Load(string path)
    {
        using var stream = File.OpenRead(path);
        using var reader = new BinaryReader(stream);

        if (stream.Length < HeaderSize || reader.ReadInt32() != Signature)
        {
            throw new InvalidDataException($"{path} is not a nature file.");
        }

        var version = reader.ReadInt32();

        if (version != Version)
        {
            throw new InvalidDataException($"{path} has version {version}, but only {Version} is supported.");
        }

        var count = reader.ReadInt32();

        // Checked before allocating, because a damaged header could ask for any amount of memory.
        if (count < 0 || stream.Length - HeaderSize != (long)count * ObjectSize)
        {
            throw new InvalidDataException($"{path} does not contain {count} objects.");
        }

        var result = new NatureObject[count];

        for (var i = 0; i < count; i++)
        {
            result[i] = new NatureObject(
                (NatureKind)reader.ReadInt32(),
                reader.ReadSingle(),
                reader.ReadSingle(),
                reader.ReadSingle(),
                reader.ReadSingle());

            if (!IsValid(result[i]))
            {
                throw new InvalidDataException($"{path}: object {i} is not valid: {result[i]}");
            }
        }

        return result;
    }

    public static void Save(string path, ReadOnlySpan<NatureObject> objects)
    {
        // Replaces the file in one step, so an error while writing does not destroy the old one.
        var temporaryPath = path + ".tmp";

        using (var writer = new BinaryWriter(File.Create(temporaryPath)))
        {
            writer.Write(Signature);
            writer.Write(Version);
            writer.Write(objects.Length);

            foreach (ref readonly var item in objects)
            {
                writer.Write((int)item.Kind);
                writer.Write(item.X);
                writer.Write(item.Z);
                writer.Write(item.Yaw);
                writer.Write(item.Scale);
            }
        }

        File.Move(temporaryPath, path, overwrite: true);
    }

    private static bool IsValid(in NatureObject item) =>
        Enum.IsDefined(item.Kind) &&
        float.IsFinite(item.X) &&
        float.IsFinite(item.Z) &&
        float.IsFinite(item.Yaw) &&
        item.Scale is >= NatureObject.MinScale and <= NatureObject.MaxScale;
}
