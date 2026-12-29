#include "Car.hlsli"

struct VertexOutput
{
    float4 Position : SV_Position;
    float3 Normal : NORMAL;
    float3 CameraOffset : TEXCOORD0;
    nointerpolation float Surroundings : COLOR0;
};

VertexOutput VertexMain(uint vertexId : SV_VertexID, uint instanceId : SV_InstanceID)
{
    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];
    Vertex vertex = GetVertex(vertexId);
    Instance instance = GetInstance(instanceId);

    VertexOutput output;
    output.CameraOffset = GetPosition(instance, vertex);
    output.Position = mul(view.ViewProjection, float4(output.CameraOffset, 1));
    output.Normal = GetNormal(instance, vertex);
    output.Surroundings = instance.Surroundings;

    return output;
}

// The windows of a car, which blend with what is behind them.
float4 FragmentMain(VertexOutput input) : SV_Target
{
    // The share of the light from behind that the tinted glass swallows.
    static const float tint = 0.55;

    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];
    float3 normal = normalize(input.Normal);
    float fresnel = GetFresnel(normal, input.CameraOffset);
    float alpha = lerp(tint, 1, fresnel);
    float3 color = GetMirrored(view, normal, input.CameraOffset, input.Surroundings) * fresnel;

    // Blending multiplies with alpha again. What is behind already has its fog, so only the rest of it is added.
    float4 fog = GetFog(view, input.CameraOffset, input.Position.xy);

    return float4(color * fog.a / alpha + fog.rgb, alpha);
}
