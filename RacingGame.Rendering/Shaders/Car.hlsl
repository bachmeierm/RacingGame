#include "Fog.hlsli"
#include "Lighting.hlsli"
#include "Sky.hlsli"

// Must match CarLamp.cs.
static const uint Headlamp = 1;
static const uint Taillamp = 2;

// Must match CarVertex.cs.
struct Vertex
{
    float3 Position;
    float3 Normal;
    float3 Color;
    float Paint;
    float Gloss;
    uint Lamp;
};

// Must match CarInstance.cs.
struct Instance
{
    int Shape;
    float3 Position;
    float4 Rotation;
    float3 Scale;
    float3 Color;
    float3 HeadlampGlow;
    float3 TaillampGlow;
};

// Must match CarRenderer.cs.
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
    float3 CameraOffset : TEXCOORD0;
    nointerpolation float3 Color : COLOR0;
    nointerpolation float3 Emission : COLOR1;
    nointerpolation float Gloss : COLOR2;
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
    float3 position = instance.Position + Rotate(instance.Rotation, vertex.Position * instance.Scale);

    VertexOutput output;
    output.Position = mul(view.ViewProjection, float4(position, 1));
    output.Normal = Rotate(instance.Rotation, normalize(vertex.Normal / instance.Scale));
    output.CameraOffset = position;
    output.Color = lerp(vertex.Color, instance.Color, vertex.Paint);
    output.Emission = vertex.Lamp == Headlamp
        ? instance.HeadlampGlow
        : vertex.Lamp == Taillamp ? instance.TaillampGlow : 0;
    output.Gloss = vertex.Gloss;

    return output;
}

// What a glossy surface mirrors: the sky, the dark ground, the moon and all lamps.
float3 GetMirrored(ViewConstants view, float3 normal, float3 position)
{
    // The clear coat is not perfectly smooth, so lamps become spots of this size.
    static const float smoothness = 220;
    static const float lampStrength = 14;

    // The sky is brighter than in the picture, because shapes in the dark are only recognized by their reflections.
    static const float skyStrength = 5;

    float3 toCamera = -normalize(position);
    float3 direction = reflect(-toCamera, normal);
    float3 mirrored = GetSkyColor(view, direction) * skyStrength * smoothstep(-0.12, 0.06, direction.y);

    mirrored += view.MoonColor * lampStrength * pow(saturate(dot(direction, view.MoonDirection)), smoothness);

    LampList lamps = GetLamps(view, position);

    for (uint i = 0; i < lamps.GetCount(); i++)
    {
        float3 toLight;
        SpotLight lamp = GetLamp(view, lamps, i);
        float3 arriving = GetArrivingLight(lamp, position, toLight);

        [branch]
        if (any(arriving > 0))
        {
            mirrored += arriving * lampStrength * pow(saturate(dot(direction, toLight)), smoothness);
        }
    }

    float fresnel = 0.06 + 0.94 * pow(1 - saturate(dot(normal, toCamera)), 5);

    return mirrored * fresnel;
}

float4 FragmentMain(VertexOutput input) : SV_Target
{
    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];
    float3 normal = normalize(input.Normal);
    float3 color = ShadeSurface(view, input.Color, normal, input.CameraOffset);
    color += GetMirrored(view, normal, input.CameraOffset) * input.Gloss + input.Emission;

    return float4(ApplyFog(view, color, input.CameraOffset, input.Position.xy), 1);
}
