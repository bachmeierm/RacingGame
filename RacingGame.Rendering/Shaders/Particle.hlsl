#include "Fog.hlsli"
#include "Lighting.hlsli"

// Must match ParticleInstance.cs.
struct Particle
{
    float3 Position;
    float Radius;
    float3 Stretch;
    float4 Color;
    float4 Ground;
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
    float4 Color : COLOR;

    // The height above the ground, 1 where the particle has its full opacity.
    float Height : HEIGHT;
};

// Clouds have no surface, so light from every direction counts in full. The moon only reaches a part of them.
float3 ShadeCloud(ViewConstants view, float3 color, float3 position)
{
    // The most light of lamps that a cloud reflects. Smoke right in front of headlights would blind the player.
    static const float maxLampLight = 1.6;

    float3 lampLight = 0;

    LampList lamps = GetLamps(view, position);

    for (uint i = 0; i < lamps.GetCount(); i++)
    {
        float3 toLight;
        lampLight += GetArrivingLight(GetLamp(view, lamps, i), position, toLight);
    }

    float brightest = max(lampLight.r, max(lampLight.g, lampLight.b));
    lampLight /= 1 + brightest / maxLampLight;

    return color * (view.MoonColor * 0.5 + view.SkyColor + lampLight);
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
    output.Color = particle.Color;
    output.Color.a *= particle.Radius / radius;
    output.Height = any(particle.Ground.xyz)
        ? (dot(particle.Ground.xyz, position) + particle.Ground.w) / (radius * 0.6)
        : 1;

    if (particle.IsLit)
    {
        // The camera follows the car through its own clouds. Close ones would cover the whole picture.
        static const float invisibleDistance = 1.5;
        static const float fullDistance = 5.5;

        output.Color.rgb = ShadeCloud(view, particle.Color.rgb, particle.Position);
        output.Color.a *= smoothstep(invisibleDistance, fullDistance, length(particle.Position));
    }

    // Overlapping clouds cover the picture many times, so fog for every pixel would be expensive. It hardly changes
    // within a particle. Its grid has no cells behind the camera.
    float2 screen = output.Position.xy / max(output.Position.w, 0.01) * float2(0.5, -0.5) + 0.5;
    output.Color.rgb = ApplyFog(view, output.Color.rgb, position, saturate(screen) / view.PixelSize);

    if (output.Color.a <= 0)
    {
        // Without an area, nothing is drawn.
        output.Position = 0;
    }

    return output;
}

float4 FragmentMain(VertexOutput input) : SV_Target
{
    float falloff = saturate(1 - dot(input.Corner, input.Corner));

    float opacity = input.Color.a * falloff * falloff * saturate(input.Height);

    return float4(input.Color.rgb, opacity);
}
