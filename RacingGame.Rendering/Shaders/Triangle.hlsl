#include "Bindless.hlsli"

// The structs must match Renderer.cs.

struct Vertex
{
    float2 Position;
    float2 TextureCoordinate;
};

struct ViewData
{
    float2 Scale;
};

struct Constants
{
    uint VertexBuffer;
    uint ViewBuffer;
    uint ViewIndex;
    uint Texture;
    uint Sampler;
};

[[vk::binding(BufferBinding, 0)]] StructuredBuffer<Vertex> VertexBuffers[];
[[vk::binding(BufferBinding, 0)]] StructuredBuffer<ViewData> ViewBuffers[];
[[vk::push_constant]] Constants constants;

struct VertexOutput
{
    float4 Position : SV_Position;
    float2 TextureCoordinate : TEXCOORD;
};

VertexOutput VertexMain(uint vertexId : SV_VertexID)
{
    Vertex vertex = VertexBuffers[constants.VertexBuffer][vertexId];
    ViewData view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];

    VertexOutput output;
    output.Position = float4(vertex.Position * view.Scale, 0, 1);
    output.TextureCoordinate = vertex.TextureCoordinate;

    return output;
}

float4 FragmentMain(VertexOutput input) : SV_Target
{
    return Textures[constants.Texture].Sample(Samplers[constants.Sampler], input.TextureCoordinate);
}
