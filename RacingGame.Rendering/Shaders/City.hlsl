#include "Fog.hlsli"
#include "Sky.hlsli"

// Must match CityLight.cs.
struct CityLight
{
    float3 Position;
    float Radius;
    float3 Color;
};

// Must match CityRenderer.cs.
struct Constants
{
    uint ViewBuffer;
    uint ViewIndex;
    uint LightBuffer;
};

[[vk::binding(BufferBinding, 0)]] StructuredBuffer<CityLight> CityLightBuffers[];
[[vk::push_constant]] Constants constants;

struct VertexOutput
{
    float4 Position : SV_Position;
    float2 Corner : CORNER;
    float3 CameraOffset : TEXCOORD0;
    nointerpolation float4 Color : COLOR;
};

VertexOutput VertexMain(uint vertexId : SV_VertexID, uint instanceId : SV_InstanceID)
{
    static const float2 corners[6] =
    {
        float2(-1, -1), float2(1, -1), float2(1, 1),
        float2(-1, -1), float2(1, 1), float2(-1, 1)
    };

    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];
    CityLight light = CityLightBuffers[constants.LightBuffer][instanceId];
    float3 center = view.CityPosition + light.Position;
    float distance = length(center);

    // Lights that are smaller than a pixel would flicker. They become larger and more transparent instead.
    float pixelSize = 2 * length(view.Up) * view.PixelSize.y * distance;
    float radius = max(light.Radius, pixelSize * 1.1);
    float coverage = light.Radius / radius;
    float2 corner = corners[vertexId];

    VertexOutput output;
    output.CameraOffset = center + (normalize(view.Right) * corner.x + normalize(view.Up) * corner.y) * radius;
    output.Position = mul(view.ViewProjection, float4(output.CameraOffset, 1));
    output.Corner = corner;
    output.Color = float4(
        light.Color * view.CityBrightness, coverage * coverage * exp(-distance / HazeDistance));

    return output;
}

float4 FragmentMain(VertexOutput input) : SV_Target
{
    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];
    float falloff = saturate(1 - dot(input.Corner, input.Corner));
    float passing = GetFog(view, input.CameraOffset, input.Position.xy).a;

    return float4(input.Color.rgb, input.Color.a * falloff * passing);
}
