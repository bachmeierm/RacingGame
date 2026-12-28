#include "Lighting.hlsli"
#include "View.hlsli"

// Must match BoxRenderer.cs.
struct Vertex
{
    float3 Position;
    float3 Normal;
};

// Must match BoxInstance.cs.
struct Instance
{
    float3 Position;
    float4 Rotation;
    float3 HalfSize;
    float3 Color;
};

// Must match BoxRenderer.cs.
struct Constants
{
    uint ViewBuffer;
    uint ViewIndex;
    uint VertexBuffer;
    uint InstanceBuffer;
    uint FirstInstance;
};

[[vk::binding(BufferBinding, 0)]] StructuredBuffer<Vertex> VertexBuffers[];
[[vk::binding(BufferBinding, 0)]] StructuredBuffer<Instance> InstanceBuffers[];
[[vk::push_constant]] Constants constants;

struct VertexOutput
{
    float4 Position : SV_Position;
    float3 Normal : NORMAL;
    nointerpolation float3 Color : COLOR;
};

float3 Rotate(float4 rotation, float3 value)
{
    float3 t = 2 * cross(rotation.xyz, value);
    return value + rotation.w * t + cross(rotation.xyz, t);
}

VertexOutput VertexMain(uint vertexId : SV_VertexID, uint instanceId : SV_InstanceID)
{
    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];
    Vertex vertex = VertexBuffers[constants.VertexBuffer][vertexId];
    Instance instance = InstanceBuffers[constants.InstanceBuffer][constants.FirstInstance + instanceId];

    float3 position = instance.Position + Rotate(instance.Rotation, vertex.Position * instance.HalfSize);

    VertexOutput output;
    output.Position = mul(view.ViewProjection, float4(position, 1));
    output.Normal = Rotate(instance.Rotation, vertex.Normal);
    output.Color = instance.Color;

    return output;
}

float4 FragmentMain(VertexOutput input) : SV_Target
{
    return float4(ShadeSurface(input.Color, normalize(input.Normal)), 1);
}
