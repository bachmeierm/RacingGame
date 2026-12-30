#include "Car.hlsli"

struct VertexOutput
{
    float4 Position : SV_Position;
    float3 Normal : NORMAL;
    float3 CameraOffset : TEXCOORD0;
    nointerpolation float3 Color : COLOR0;
    nointerpolation float3 Emission : COLOR1;
    nointerpolation float Gloss : COLOR2;
    nointerpolation float Surroundings : COLOR3;
    float Crumpling : TEXCOORD1;
};

VertexOutput VertexMain(uint vertexId : SV_VertexID, uint instanceId : SV_InstanceID)
{
    // Displays are on together with the lamps, but much darker.
    static const float displayGlow = 0.05;

    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];
    Vertex vertex = GetVertex(vertexId);
    Instance instance = GetInstance(instanceId);

    DentedPoint corner = GetDentedPoint(instance, vertex);

    VertexOutput output;
    output.CameraOffset = GetPosition(instance, corner);
    output.Position = mul(view.ViewProjection, float4(output.CameraOffset, 1));
    output.Normal = GetNormal(instance, vertex);
    output.Color = lerp(vertex.Color, instance.Color, vertex.Paint);
    output.Emission = vertex.Lamp == Headlamp
        ? instance.HeadlampGlow
        : vertex.Lamp == Taillamp ? instance.TaillampGlow
        : vertex.Lamp == Display ? vertex.Color * instance.HeadlampGlow.r * displayGlow : 0;
    output.Gloss = vertex.Gloss * lerp(1, instance.Gloss, vertex.Paint);
    output.Surroundings = instance.Surroundings;
    output.Crumpling = corner.Crumpling;

    return output;
}

float4 FragmentMain(VertexOutput input) : SV_Target
{
    // How much darker and duller broken paint is.
    static const float paintLoss = 0.55;

    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];
    float3 normal = GetCrumpledNormal(normalize(input.Normal), input.CameraOffset, input.Crumpling);
    float intact = 1 - paintLoss * input.Crumpling;
    float3 color = ShadeSurface(view, input.Color * intact, normal, input.CameraOffset);
    float3 mirrored = GetMirrored(view, normal, input.CameraOffset, input.Surroundings);
    color += mirrored * (GetFresnel(normal, input.CameraOffset) * input.Gloss * intact);

    // Crumpled lamps are broken.
    color += input.Emission * saturate(1 - 2 * input.Crumpling);


    return float4(ApplyFog(view, color, input.CameraOffset, input.Position.xy), 1);
}
