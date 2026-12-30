#pragma once

#include "Fog.hlsli"
#include "Lighting.hlsli"
#include "Sky.hlsli"

// Must match CarLamp.cs.
static const uint Headlamp = 1;
static const uint Taillamp = 2;
static const uint Display = 3;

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

// Must match CarDents.cs.
static const uint DentCount = 4;

// Must match CarDent.cs.
struct Dent
{
    float3 Position;
    float3 Push;
};

// Must match CarInstance.cs.
struct Instance
{
    int Shape;
    float3 Position;
    float4 Rotation;
    float3 Scale;
    float3 Color;
    float Gloss;
    float3 HeadlampGlow;
    float3 TaillampGlow;
    float Surroundings;
    Dent Dents[DentCount];
};

// A corner of the body after all impacts.
struct DentedPoint
{
    // Relative to the center of the body in meters, before and after the impacts.
    float3 Original;
    float3 Position;

    // How crumpled the metal is and how much the glass has suffered, from 0 to 1.
    float Crumpling;
    float Cracks;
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

float3 Rotate(float4 rotation, float3 value)
{
    float3 t = 2 * cross(rotation.xyz, value);
    return value + rotation.w * t + cross(rotation.xyz, t);
}

Vertex GetVertex(uint vertexId)
{
    return VertexBuffers[constants.VertexBuffer][vertexId];
}

Instance GetInstance(uint instanceId)
{
    return InstanceBuffers[constants.InstanceBuffer][constants.FirstInstance + instanceId];
}

DentedPoint GetDentedPoint(Instance instance, Vertex vertex)
{
    static const float maxDepth = 0.4;
    static const float minRadius = 0.35;
    static const float radiusPerDepth = 1.9;
    static const float crackRadius = 2.6;

    DentedPoint result;
    result.Original = vertex.Position * instance.Scale;
    result.Position = result.Original;
    result.Crumpling = 0;
    result.Cracks = 0;

    for (uint i = 0; i < DentCount; i++)
    {
        Dent dent = instance.Dents[i];
        float depth = length(dent.Push);

        if (depth == 0)
        {
            continue;
        }

        float distance = length(result.Original - dent.Position);
        float strength = saturate(depth / maxDepth);
        float weight = 1 - smoothstep(0, minRadius + radiusPerDepth * depth, distance);

        // Metal folds instead of moving evenly. Corners at the same place move together, so no gaps open.
        float3 wave = result.Original * 13;
        float fold = sin(wave.x + 0.7 * wave.y) * sin(1.1 * wave.y + 0.6 * wave.z) + sin(wave.z - 0.5 * wave.x) * 0.5;
        result.Position += (dent.Push + float3(0.3, 0.45, 0.3) * (fold * depth)) * weight;
        result.Crumpling = max(result.Crumpling, saturate(weight * strength * 2));
        result.Cracks += strength * saturate(1 - distance / crackRadius);
    }

    return result;
}

float3 GetPosition(Instance instance, DentedPoint corner)
{
    return instance.Position + Rotate(instance.Rotation, corner.Position);
}

// The folds of crumpled metal are flat, so the normal of the triangle fits better than the smooth one.
float3 GetCrumpledNormal(float3 normal, float3 position, float crumpling)
{
    if (crumpling <= 0)
    {
        return normal;
    }

    float3 flat = cross(ddx(position), ddy(position));
    flat *= dot(flat, normal) < 0 ? -1 : 1;

    return normalize(lerp(normal, flat / max(length(flat), 1e-12), crumpling));
}

float3 GetNormal(Instance instance, Vertex vertex)
{
    return Rotate(instance.Rotation, normalize(vertex.Normal / instance.Scale));
}

// The lit windows and signs of a street that a car mirrors. The real ones are not known here, so they are invented.
// They stay in their place in the world, so that they glide over the paint while the car drives.
float3 GetMirroredStreet(ViewConstants view, float3 position, float3 direction)
{
    static const float distance = 13;
    static const float carHeight = 0.7;
    static const float2 windowSize = float2(4, 3.2);
    static const float litShare = 0.35;

    float level = max(length(direction.xz), 0.08);
    float3 hit = position - view.Lamps.Origin + direction * (distance / level);
    float height = carHeight + direction.y * distance / level;

    if (height < 0 || height > 40)
    {
        return 0;
    }

    float3 cell = floor(float3(hit.x / windowSize.x, height / windowSize.y, hit.z / windowSize.x));
    float3 inside = frac(float3(hit.x / windowSize.x, height / windowSize.y, hit.z / windowSize.x));
    float3 random = frac(sin(float3(
        dot(cell, float3(127.1, 311.7, 74.7)),
        dot(cell, float3(269.5, 183.3, 246.1)),
        dot(cell, float3(113.5, 271.9, 124.6)))) * 43758.5453);

    // Soft edges, because the paint is not a perfect mirror.
    float shape = smoothstep(0, 0.3, inside.y) * smoothstep(1, 0.7, inside.y) *
                  smoothstep(0, 0.25, inside.x) * smoothstep(1, 0.75, inside.x) *
                  smoothstep(0, 0.25, inside.z) * smoothstep(1, 0.75, inside.z);

    // Shops and signs are close to the street, darker windows above them.
    float3 warm = lerp(float3(1, 0.62, 0.3), float3(0.75, 0.85, 1), random.y);
    float3 neon = saturate(abs(frac(random.y + float3(0, 0.67, 0.33)) * 6 - 3) - 1);
    float3 color = cell.y < 2 ? lerp(warm, neon * 1.6, step(0.5, random.z)) * 1.6 : warm * 0.5;

    return color * (step(random.x, litShare) * shape * smoothstep(40, 12, height));
}

float GetFresnel(float3 normal, float3 position)
{
    return 0.06 + 0.94 * pow(1 - saturate(dot(normal, -normalize(position))), 5);
}

// What a glossy surface mirrors: the sky, the street, the dark ground, the moon and all lamps.
float3 GetMirrored(ViewConstants view, float3 normal, float3 position, float surroundings)
{
    // The clear coat is not perfectly smooth, so lamps become spots of this size.
    static const float smoothness = 220;
    static const float lampStrength = 14;

    // The sky is brighter than in the picture, because shapes in the dark are only recognized by their reflections.
    static const float skyStrength = 5;

    float3 toCamera = -normalize(position);
    float3 direction = reflect(-toCamera, normal);
    float3 mirrored = GetSkyColor(view, direction) * skyStrength * smoothstep(-0.12, 0.06, direction.y);

    [branch]
    if (surroundings > 0)
    {
        mirrored += GetMirroredStreet(view, position, direction) * surroundings;
    }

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

    return mirrored;
}
