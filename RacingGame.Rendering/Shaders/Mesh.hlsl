#include "Grid.hlsli"
#include "View.hlsli"

// Must match MeshVertex.cs.
struct Vertex
{
    float3 Position;
    float3 Normal;
};

// Must match MeshRenderer.cs.
struct Constants
{
    uint ViewBuffer;
    uint ViewIndex;
    uint VertexBuffer;
    float3 Position;
};

[[vk::binding(BufferBinding, 0)]] StructuredBuffer<Vertex> VertexBuffers[];
[[vk::push_constant]] Constants constants;

struct VertexOutput
{
    float4 Position : SV_Position;
    float3 Normal : NORMAL;
    float2 PatternPosition : TEXCOORD0;
    float3 CameraOffset : TEXCOORD1;
};

VertexOutput VertexMain(uint vertexId : SV_VertexID)
{
    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];
    Vertex vertex = VertexBuffers[constants.VertexBuffer][vertexId];
    float3 position = constants.Position + vertex.Position;

    VertexOutput output;
    output.Position = mul(view.ViewProjection, float4(position, 1));
    output.Normal = vertex.Normal;
    output.PatternPosition = position.xz + view.GroundPosition.xz;
    output.CameraOffset = position;

    return output;
}

float4 FragmentMain(VertexOutput input) : SV_Target
{
    return float4(ShadeGrid(input.PatternPosition, normalize(input.Normal), input.CameraOffset), 1);
}
