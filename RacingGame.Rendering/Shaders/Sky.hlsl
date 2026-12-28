#include "Fog.hlsli"

// Must match SkyRenderer.cs.
struct Constants
{
    uint ViewBuffer;
    uint ViewIndex;
};

[[vk::push_constant]] Constants constants;

struct VertexOutput
{
    float4 Position : SV_Position;
    float3 Direction : DIRECTION;
};

// One triangle that covers the whole picture.
VertexOutput VertexMain(uint vertexId : SV_VertexID)
{
    // Not quite infinitely far away, because the empty depth buffer already is.
    static const float depth = 1e-9;

    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];
    float2 corner = float2((vertexId << 1) & 2, vertexId & 2) * 2 - 1;

    VertexOutput output;
    output.Position = float4(corner, depth, 1);
    output.Direction = view.Forward + view.Right * corner.x + view.Up * corner.y;

    return output;
}

float4 FragmentMain(VertexOutput input) : SV_Target
{
    static const float3 zenithColor = float3(0.0015, 0.0025, 0.007);
    static const float3 horizonColor = float3(0.008, 0.013, 0.028);

    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];
    float3 direction = normalize(input.Direction);
    float3 color = lerp(horizonColor, zenithColor, sqrt(saturate(direction.y)));

    return float4(ApplyFog(view, color, direction * FogEnd, input.Position.xy), 1);
}
