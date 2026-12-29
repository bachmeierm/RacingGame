#include "Fog.hlsli"
#include "Lighting.hlsli"

// Must match SkidMarkInstance.cs.
struct Mark
{
    float3 Start;
    float3 StartSide;
    float3 End;
    float3 EndSide;
    float3 Normal;
    float StartOpacity;
    float EndOpacity;
};

// Must match SkidMarkRenderer.cs.
struct Constants
{
    uint ViewBuffer;
    uint ViewIndex;
    uint MarkBuffer;
    uint FirstMark;
};

[[vk::binding(BufferBinding, 0)]] StructuredBuffer<Mark> MarkBuffers[];
[[vk::push_constant]] Constants constants;

struct VertexOutput
{
    float4 Position : SV_Position;
    float Across : ACROSS;
    float Opacity : OPACITY;
    nointerpolation float3 Normal : NORMAL;
    float3 CameraOffset : TEXCOORD0;
};

VertexOutput VertexMain(uint vertexId : SV_VertexID, uint instanceId : SV_InstanceID)
{
    // Far enough above the ground that the depth test can tell them apart.
    static const float height = 0.02;

    // X goes from the left to the right edge, Y from the start to the end.
    static const float2 corners[6] =
    {
        float2(-1, 0), float2(1, 0), float2(1, 1),
        float2(-1, 0), float2(1, 1), float2(-1, 1)
    };

    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];
    Mark mark = MarkBuffers[constants.MarkBuffer][constants.FirstMark + instanceId];
    float2 corner = corners[vertexId];

    float3 middle = corner.y > 0 ? mark.End : mark.Start;
    float3 side = corner.y > 0 ? mark.EndSide : mark.StartSide;
    float3 position = middle + side * corner.x + mark.Normal * height;

    VertexOutput output;
    output.Position = mul(view.ViewProjection, float4(position, 1));
    output.Across = corner.x;
    output.Opacity = corner.y > 0 ? mark.EndOpacity : mark.StartOpacity;
    output.Normal = mark.Normal;
    output.CameraOffset = position;

    return output;
}

float4 FragmentMain(VertexOutput input) : SV_Target
{
    static const float3 rubber = float3(0.006, 0.006, 0.007);

    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];
    float edge = saturate((1 - abs(input.Across)) * 4);
    float3 color = ShadeSurface(view, rubber, input.Normal, input.CameraOffset);

    return float4(ApplyFog(view, color, input.CameraOffset, input.Position.xy), input.Opacity * edge);
}
