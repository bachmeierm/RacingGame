#include "Fog.hlsli"
#include "Lighting.hlsli"

// Must match BoxRenderer.cs.
struct Vertex
{
    float3 Position;
    float3 Normal;
};

// Must match BoxInstance.cs. Fills the box with one of the shapes from BoxRenderer.cs.
struct Instance
{
    float3 Position;
    float4 Rotation;
    float3 HalfSize;
    float3 Color;
    float3 StripeColor;
    float3 Emission;
    float Reflection;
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
    float StripePhase : PHASE;
    nointerpolation float3 Color : COLOR0;
    nointerpolation float3 StripeColor : COLOR1;
    nointerpolation float3 Emission : COLOR2;
    nointerpolation float Reflection : COLOR3;
    float3 CameraOffset : TEXCOORD0;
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
    // Stretching a slanted side turns its normal the other way.
    output.Normal = Rotate(instance.Rotation, normalize(vertex.Normal / instance.HalfSize));
    output.StripePhase = vertex.Position.z * 0.5 + vertex.Position.y * 0.25 + 0.75;
    output.Color = instance.Color;
    output.StripeColor = instance.StripeColor;
    output.Emission = instance.Emission;
    output.Reflection = instance.Reflection;
    output.CameraOffset = position;

    return output;
}

float4 FragmentMain(VertexOutput input) : SV_Target
{
    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];

    // Each color covers half of the pattern. The edge is as wide as a pixel, so that it does not flicker.
    float distanceToEdge = 0.25 - abs(frac(input.StripePhase) - 0.5);
    float stripe = saturate(0.5 + distanceToEdge / max(fwidth(input.StripePhase), 1e-6));
    float3 color = lerp(input.Color, input.StripeColor, stripe);

    color = ShadeSurface(view, color, normalize(input.Normal), input.CameraOffset, input.Reflection);

    return float4(ApplyFog(view, color + input.Emission, input.CameraOffset, input.Position.xy), 1);
}
