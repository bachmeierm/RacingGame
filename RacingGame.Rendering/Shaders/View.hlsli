#pragma once

#include "Bindless.hlsli"

// Must match Fog.cs.
struct FogSettings
{
    float Density;
    float Height;
    float Patchiness;
    float Brightness;
    float LampBrightness;
};

// Must match LampConstants.cs, which describes the fields.
struct LampConstants
{
    float3 Origin;
    float2 GridOffset;
    uint Columns;
    uint Rows;
    uint LampBuffer;
    uint CellBuffer;
    uint IndexBuffer;
    uint BrokenBuffer;
    uint FirstBroken;
};

// Must match ViewConstants.cs, which describes the fields. Positions are relative to the camera.
struct ViewConstants
{
    float4x4 ViewProjection;
    float3 Right;
    float3 Up;
    float3 Forward;
    float2 PixelSize;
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
    FogSettings Fog;
    float FogRange;
    float3 FogPatternPosition;
    uint FogVolume;
    uint FogSampler;
    float3 CityPosition;
    float CityBrightness;
    LampConstants Lamps;
    float4x4 MirrorProjection;
    uint MirrorTexture;
    uint BlurredMirrorTexture;
    bool HasMirror;
    bool IsMirror;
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
