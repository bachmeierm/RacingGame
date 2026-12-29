#pragma once

#include "View.hlsli"

// Must match LampGrid.cs.
static const float LampCellSize = 16;

// Must match LampCell.cs.
struct LampCell
{
    uint First;
    uint Count;
};

[[vk::binding(BufferBinding, 0)]] StructuredBuffer<LampCell> LampCellBuffers[];
[[vk::binding(BufferBinding, 0)]] StructuredBuffer<uint> UintBuffers[];

// All lamps that can reach a position relative to the camera: first those that move, then those of the grid.
struct LampList
{
    uint MovingCount;
    LampCell Cell;

    uint GetCount()
    {
        return MovingCount + Cell.Count;
    }
};

LampList GetLamps(ViewConstants view, float3 position)
{
    LampList list;
    list.MovingCount = view.LightCount;
    list.Cell.First = 0;
    list.Cell.Count = 0;

    float2 cell = floor((position.xz - view.Lamps.Origin.xz - view.Lamps.GridOffset) / LampCellSize);

    if (all(cell >= 0) && all(cell < float2(view.Lamps.Columns, view.Lamps.Rows)))
    {
        list.Cell = LampCellBuffers[view.Lamps.CellBuffer][uint(cell.y) * view.Lamps.Columns + uint(cell.x)];
    }

    return list;
}

// The position of the result is relative to the camera. A broken lamp is black.
SpotLight GetLamp(ViewConstants view, LampList list, uint index)
{
    if (index < list.MovingCount)
    {
        return LightBuffers[view.LightBuffer][view.FirstLight + index];
    }

    uint number = UintBuffers[view.Lamps.IndexBuffer][list.Cell.First + index - list.MovingCount];
    uint broken = UintBuffers[view.Lamps.BrokenBuffer][view.Lamps.FirstBroken + number / 32];
    SpotLight lamp = LightBuffers[view.Lamps.LampBuffer][number];
    lamp.Position += view.Lamps.Origin;
    lamp.Color *= (broken >> (number % 32) & 1) == 0 ? 1 : 0;

    return lamp;
}
