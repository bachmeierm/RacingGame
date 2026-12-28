#pragma once

#include "Bindless.hlsli"

// Must match ViewConstants.cs. Positions are relative to the camera.
struct ViewConstants
{
    float4x4 ViewProjection;
    float3 GroundPosition;
};

[[vk::binding(BufferBinding, 0)]] StructuredBuffer<ViewConstants> ViewBuffers[];
