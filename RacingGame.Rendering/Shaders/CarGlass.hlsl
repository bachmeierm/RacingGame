#include "Car.hlsli"

struct VertexOutput
{
    float4 Position : SV_Position;
    float3 Normal : NORMAL;
    float3 CameraOffset : TEXCOORD0;
    nointerpolation float Surroundings : COLOR0;
    float3 BodyPosition : TEXCOORD1;
    float Crumpling : TEXCOORD2;
    float Cracks : TEXCOORD3;
};

// Broken safety glass consists of small shards, some of which fall out.
// x: how close the edge of the shard is, from 0 to 1, y: a random number for the shard
float2 GetShard(float3 position)
{
    static const float shardSize = 0.1;
    static const float edgeWidth = 0.09;

    float3 cell = floor(position / shardSize);
    float3 inside = frac(position / shardSize);
    float closest = 8;
    float second = 8;
    float shard = 0;

    for (int x = -1; x <= 1; x++)
    {
        for (int y = -1; y <= 1; y++)
        {
            for (int z = -1; z <= 1; z++)
            {
                float3 neighbor = float3(x, y, z);
                float3 random = frac(sin(float3(
                    dot(cell + neighbor, float3(127.1, 311.7, 74.7)),
                    dot(cell + neighbor, float3(269.5, 183.3, 246.1)),
                    dot(cell + neighbor, float3(113.5, 271.9, 124.6)))) * 43758.5453);
                float distance = length(neighbor + random - inside);

                if (distance < closest)
                {
                    second = closest;
                    closest = distance;
                    shard = random.x;
                }
                else
                {
                    second = min(second, distance);
                }
            }
        }
    }

    return float2(1 - smoothstep(0, edgeWidth, second - closest), shard);
}

VertexOutput VertexMain(uint vertexId : SV_VertexID, uint instanceId : SV_InstanceID)
{
    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];
    Vertex vertex = GetVertex(vertexId);
    Instance instance = GetInstance(instanceId);

    DentedPoint corner = GetDentedPoint(instance, vertex);

    VertexOutput output;
    output.CameraOffset = GetPosition(instance, corner);
    output.Position = mul(view.ViewProjection, float4(output.CameraOffset, 1));
    output.Normal = GetNormal(instance, vertex);
    output.Surroundings = instance.Surroundings;
    output.BodyPosition = corner.Original;
    output.Crumpling = corner.Crumpling;
    output.Cracks = corner.Cracks;

    return output;
}

// The windows of a car, which blend with what is behind them.
float4 FragmentMain(VertexOutput input) : SV_Target
{
    // The share of the light from behind that the tinted glass swallows.
    static const float tint = 0.55;

    // From these strengths on, glass gets cracks and loses shards.
    static const float minCracks = 0.08;
    static const float minHoles = 0.45;
    static const float3 crackColor = 0.6;

    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];
    float3 normal = GetCrumpledNormal(normalize(input.Normal), input.CameraOffset, input.Crumpling);
    float crack = 0;

    if (input.Cracks > minCracks)
    {
        float2 shard = GetShard(input.BodyPosition);

        // Nothing instead of a discarded pixel, which would need another feature of the GPU.
        if (shard.y < (input.Cracks - minHoles) * 1.5)
        {
            return 0;
        }

        // Weak impacts only crack a part of the shards.
        crack = shard.x * step(shard.y, input.Cracks * 2.5);
    }

    float fresnel = GetFresnel(normal, input.CameraOffset);
    float alpha = lerp(tint, 1, fresnel);
    float3 color = GetMirrored(view, normal, input.CameraOffset, input.Surroundings) * fresnel;

    if (crack > 0)
    {
        color = lerp(color, ShadeSurface(view, crackColor, normal, input.CameraOffset), crack);
        alpha = lerp(alpha, 1, crack * 0.8);
    }

    // Blending multiplies with alpha again. What is behind already has its fog, so only the rest of it is added.
    float4 fog = GetFog(view, input.CameraOffset, input.Position.xy);

    return float4(color * fog.a / alpha + fog.rgb, alpha);
}
