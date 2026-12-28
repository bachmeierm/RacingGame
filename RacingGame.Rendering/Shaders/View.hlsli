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
    uint ShadowBuffer;
    uint FirstShadow;
    uint ShadowSampler;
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

// Must match ShadowMap.cs.
struct ShadowMap
{
    float4x4 ToMap;
    uint Texture;
    float TexelsPerSide;
    float TexelSize;
};

[[vk::binding(BufferBinding, 0)]] StructuredBuffer<ViewConstants> ViewBuffers[];
[[vk::binding(BufferBinding, 0)]] StructuredBuffer<SpotLight> LightBuffers[];
[[vk::binding(BufferBinding, 0)]] StructuredBuffer<ShadowMap> ShadowBuffers[];
