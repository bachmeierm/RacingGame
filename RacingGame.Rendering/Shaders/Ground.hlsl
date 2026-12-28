#include "Fog.hlsli"
#include "Grid.hlsli"
#include "Lighting.hlsli"

// Must match GroundRenderer.cs.
struct Constants
{
    uint ViewBuffer;
    uint ViewIndex;
};

[[vk::push_constant]] Constants constants;

static const float Extent = 2000;

struct VertexOutput
{
    float4 Position : SV_Position;
    float2 PatternPosition : TEXCOORD0;
    float3 CameraOffset : TEXCOORD1;
};

VertexOutput VertexMain(uint vertexId : SV_VertexID)
{
    static const float2 corners[6] =
    {
        float2(-1, -1), float2(-1, 1), float2(1, 1),
        float2(-1, -1), float2(1, 1), float2(1, -1)
    };

    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];

    // The plane follows the camera, only its pattern stays in place.
    float2 offset = corners[vertexId] * Extent;
    float3 position = float3(offset.x, -view.GroundPosition.y, offset.y);

    VertexOutput output;
    output.Position = mul(view.ViewProjection, float4(position, 1));
    output.PatternPosition = offset + view.GroundPosition.xz;
    output.CameraOffset = position;

    return output;
}

float4 FragmentMain(VertexOutput input) : SV_Target
{
    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];
    float3 color = AddGrid(float3(0.035, 0.04, 0.05), input.PatternPosition);
    color = ShadeSurface(view, color, float3(0, 1, 0), input.CameraOffset);

    return float4(ApplyFog(view, color, input.CameraOffset, input.Position.xy), 1);
}
