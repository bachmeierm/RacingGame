#include "Fog.hlsli"
#include "Lighting.hlsli"

// Must match MeshVertex.cs.
struct Vertex
{
    float3 Position;
    float3 Normal;
    float3 Color;
};

// Must match NatureInstance.cs.
struct Instance
{
    float3 Position;
    float Yaw;
    float Scale;
};

// Must match NatureRenderer.cs.
struct Constants
{
    uint ViewBuffer;
    uint ViewIndex;
    uint VertexBuffer;
    uint InstanceBuffer;
    uint FirstInstance;
    float3 Position;
    float4 Orientation;
};

[[vk::binding(BufferBinding, 0)]] StructuredBuffer<Vertex> VertexBuffers[];
[[vk::binding(BufferBinding, 0)]] StructuredBuffer<Instance> InstanceBuffers[];
[[vk::push_constant]] Constants constants;

struct VertexOutput
{
    float4 Position : SV_Position;
    float3 Normal : NORMAL;
    float3 Color : COLOR;
    float3 CameraOffset : TEXCOORD0;
};

// Rotates around the vertical axis, counterclockwise when seen from above.
float3 Turn(float3 value, float yaw)
{
    float sine, cosine;
    sincos(yaw, sine, cosine);

    return float3(value.x * cosine + value.z * sine, value.y, value.z * cosine - value.x * sine);
}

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
    float3 offset = instance.Position + Turn(vertex.Position * instance.Scale, instance.Yaw);
    float3 position = constants.Position + Rotate(constants.Orientation, offset);

    // Equal shapes differ in brightness. The rotation is as good as a random number.
    float brightness = 0.7 + 0.6 * frac(instance.Yaw * 7.3);

    VertexOutput output;
    output.Position = mul(view.ViewProjection, float4(position, 1));
    output.Normal = Rotate(constants.Orientation, Turn(vertex.Normal, instance.Yaw));
    output.Color = vertex.Color * brightness;
    output.CameraOffset = position;

    return output;
}

float4 FragmentMain(VertexOutput input) : SV_Target
{
    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];
    float3 color = ShadeSurface(view, input.Color, normalize(input.Normal), input.CameraOffset);

    return float4(ApplyFog(view, color, input.CameraOffset, input.Position.xy), 1);
}
