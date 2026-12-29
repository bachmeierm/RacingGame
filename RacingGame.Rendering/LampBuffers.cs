using System.Numerics;
using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>The lamps that never move, on the GPU.</summary>
internal sealed class LampBuffers(GraphicsDevice device) : IDisposable
{
    private LampGrid grid = LampGrid.Create([]);
    private int lampCount;
    private BufferHandle lamps;
    private BufferHandle cells;
    private BufferHandle indices;

    /// <summary>Replaces all lamps.</summary>
    public void Set(ReadOnlySpan<SpotLight> values)
    {
        Dispose();
        grid = LampGrid.Create(values);
        lampCount = values.Length;

        if (lampCount > 0)
        {
            lamps = device.CreateBuffer(values, "Lamps");
            cells = device.CreateBuffer<LampCell>(grid.Cells, "Lamp cells");
            indices = device.CreateBuffer<uint>(grid.Indices, "Lamp indices");
        }
    }

    /// <param name="origin">The origin of the lamps relative to the camera.</param>
    /// <param name="brokenLamps">One bit for each lamp that is off. Empty if all of them are on.</param>
    public LampConstants CreateConstants(Vector3 origin, ReadOnlySpan<uint> brokenLamps)
    {
        if (lampCount == 0)
        {
            return default;
        }

        var bits = device.AllocateFrameData<uint>((lampCount + 31) / 32);
        bits.Elements.Clear();
        brokenLamps[..Math.Min(brokenLamps.Length, bits.Elements.Length)].CopyTo(bits.Elements);

        return new LampConstants(
            origin,
            grid.Origin,
            (uint)grid.Columns,
            (uint)grid.Rows,
            lamps.Index,
            cells.Index,
            indices.Index,
            bits.Buffer.Index,
            bits.FirstElement);
    }

    public void Dispose()
    {
        if (lampCount > 0)
        {
            device.Destroy(lamps);
            device.Destroy(cells);
            device.Destroy(indices);
            lampCount = 0;
        }
    }
}
