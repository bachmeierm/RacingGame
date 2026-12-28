#pragma once

#include "Bindless.hlsli"

// Must match ViewConstants.cs. Positions are relative to the camera.
struct ViewConstants
{
    float4x4 ViewProjection;
    float3 GroundPosition;
    float3 MoonDirection;
    float3 MoonColor;
    float3 SkyColor;
    uint LightBuffer;
    uint FirstLight;
    uint LightCount;
};

// Must match SpotLight.cs.
struct SpotLight
{
    float3 Position;
    float3 Direction;
    float3 Color;
    float Range;
    float OuterCosine;
    float InnerCosine;
};

[[vk::binding(BufferBinding, 0)]] StructuredBuffer<ViewConstants> ViewBuffers[];
[[vk::binding(BufferBinding, 0)]] StructuredBuffer<SpotLight> LightBuffers[];
