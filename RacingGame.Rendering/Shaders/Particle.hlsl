#include "View.hlsli"

// Must match ParticleInstance.cs.
struct Particle
{
    float3 Position;
    float Radius;
    float3 Stretch;
    float4 Color;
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
    nointerpolation float4 Color : COLOR;
};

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

    float3 position = particle.Position +
                      across * (corner.x * particle.Radius) +
                      along * (corner.y * (particle.Radius + halfLength));

    VertexOutput output;
    output.Position = mul(view.ViewProjection, float4(position, 1));
    output.Corner = corner;
    output.Color = particle.Color;

    return output;
}

float4 FragmentMain(VertexOutput input) : SV_Target
{
    float falloff = saturate(1 - dot(input.Corner, input.Corner));

    return float4(input.Color.rgb, input.Color.a * falloff * falloff);
}
