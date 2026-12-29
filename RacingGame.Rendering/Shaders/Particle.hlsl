#include "Fog.hlsli"
#include "Lighting.hlsli"

// Must match ParticleInstance.cs.
struct Particle
{
    float3 Position;
    float Radius;
    float3 Stretch;
    float4 Color;
    uint IsLit;
};

// Must match ParticleRenderer.cs.
struct Constants
{
    uint ViewBuffer;
    uint ViewIndex;
    uint ParticleBuffer;
    uint FirstParticle;
};

[[vk::binding(BufferBinding, 0)]] StructuredBuffer<Particle> ParticleBuffers[];
[[vk::push_constant]] Constants constants;

struct VertexOutput
{
    float4 Position : SV_Position;
    float2 Corner : CORNER;
    float3 CameraOffset : TEXCOORD0;
    nointerpolation float4 Color : COLOR;
};

// Dust has no surface, so light from every direction counts in full. The moon only reaches a part of it.
float3 ShadeDust(ViewConstants view, float3 color, float3 position)
{
    float3 light = view.MoonColor * 0.5 + view.SkyColor;

    for (uint i = 0; i < view.LightCount; i++)
    {
        float3 toLight;
        light += GetArrivingLight(LightBuffers[view.LightBuffer][view.FirstLight + i], position, toLight);
    }

    return color * light;
}

VertexOutput VertexMain(uint vertexId : SV_VertexID, uint instanceId : SV_InstanceID)
{
    static const float2 corners[6] =
    {
        float2(-1, -1), float2(1, -1), float2(1, 1),
        float2(-1, -1), float2(1, 1), float2(-1, 1)
    };

    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];
    Particle particle = ParticleBuffers[constants.ParticleBuffer][constants.FirstParticle + instanceId];
    float2 corner = corners[vertexId];

    // The camera is the origin, so the position is also the direction of view.
    float3 toParticle = normalize(particle.Position);
    float halfLength = length(particle.Stretch) / 2;
    float3 reference = abs(toParticle.y) < 0.99 ? float3(0, 1, 0) : float3(1, 0, 0);
    float3 along = halfLength > 0 ? particle.Stretch / (halfLength * 2) : reference;
    float3 across = cross(toParticle, along);

    // A streak that points to the camera has no direction on the screen.
    float acrossLength = length(across);
    across = acrossLength > 0.001 ? across / acrossLength : normalize(cross(toParticle, reference));

    if (halfLength == 0)
    {
        along = cross(across, toParticle);
    }

    // Sparks that are thinner than a pixel would flicker. They become wider and more transparent instead.
    float pixelSize = 2 * length(view.Up) * view.PixelSize.y * length(particle.Position);
    float radius = max(particle.Radius, pixelSize * 0.75);

    float3 position = particle.Position +
                      across * (corner.x * radius) +
                      along * (corner.y * (radius + halfLength));

    VertexOutput output;
    output.Position = mul(view.ViewProjection, float4(position, 1));
    output.Corner = corner;
    output.CameraOffset = position;
    output.Color = particle.Color;
    output.Color.a *= particle.Radius / radius;

    if (particle.IsLit)
    {
        output.Color.rgb = ShadeDust(view, particle.Color.rgb, particle.Position);
    }

    return output;
}

float4 FragmentMain(VertexOutput input) : SV_Target
{
    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];
    float falloff = saturate(1 - dot(input.Corner, input.Corner));

    float3 color = ApplyFog(view, input.Color.rgb, input.CameraOffset, input.Position.xy);

    return float4(color, input.Color.a * falloff * falloff);
}
