#include "Bindless.hlsli"

// Must match ImDrawVert of Dear ImGui.
struct Vertex
{
    float2 Position;
    float2 TextureCoordinate;
    uint Color;
};

// Must match ImGuiRenderer.cs.
struct Constants
{
    float2 Scale;
    float2 Offset;
    uint VertexBuffer;
    uint FirstVertex;
    uint Texture;
    uint Sampler;
};

[[vk::binding(BufferBinding, 0)]] StructuredBuffer<Vertex> VertexBuffers[];
[[vk::push_constant]] Constants constants;

struct VertexOutput
{
    float4 Position : SV_Position;
    float2 TextureCoordinate : TEXCOORD;
    float4 Color : COLOR;
};

float3 ToLinear(float3 srgb)
{
    return select(srgb <= 0.04045, srgb / 12.92, pow((srgb + 0.055) / 1.055, 2.4));
}

VertexOutput VertexMain(uint vertexId : SV_VertexID)
{
    Vertex vertex = VertexBuffers[constants.VertexBuffer][constants.FirstVertex + vertexId];
    float4 color = float4((vertex.Color >> uint4(0, 8, 16, 24)) & 0xFF) / 255;

    VertexOutput output;
    output.Position = float4(vertex.Position * constants.Scale + constants.Offset, 0, 1);
    output.TextureCoordinate = vertex.TextureCoordinate;
    output.Color = float4(ToLinear(color.rgb), color.a);

    return output;
}

float4 FragmentMain(VertexOutput input) : SV_Target
{
    float4 texel = Textures[constants.Texture].Sample(Samplers[constants.Sampler], input.TextureCoordinate);
    return input.Color * texel;
}
