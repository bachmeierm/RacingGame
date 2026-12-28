#include "Fog.hlsli"
#include "Noise.hlsli"
#include "Sky.hlsli"

// Must match SeaRenderer.cs.
struct Constants
{
    uint ViewBuffer;
    uint ViewIndex;
};

[[vk::push_constant]] Constants constants;

static const float Extent = 40000;
static const float GlitterDistance = 5000;

// Must match Coast.cs.
static const float ShoreDistance = 1800;

struct VertexOutput
{
    float4 Position : SV_Position;
    float3 CameraOffset : TEXCOORD0;
};

VertexOutput VertexMain(uint vertexId : SV_VertexID)
{
    static const float2 corners[6] =
    {
        float2(-1, -1), float2(-1, 1), float2(1, 1),
        float2(-1, -1), float2(1, 1), float2(1, -1)
    };

    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];
    float2 offset = corners[vertexId] * Extent;
    float3 position = float3(offset.x, -view.GroundPosition.y, offset.y);

    VertexOutput output;
    output.Position = mul(view.ViewProjection, float4(position, 1));
    output.CameraOffset = position;

    return output;
}

// The normal of the waves and how rough the water looks. Waves that are smaller than a pixel only make it rougher.
float4 GetWaves(float2 position, float footprint)
{
    // The direction and number of waves within the distance after which the pattern repeats, and their steepness.
    static const float patternSize = 1280;
    static const float3 waves[6] =
    {
        float3(29, 13, 0.030), float3(-11, 47, 0.035), float3(71, 39, 0.040),
        float3(97, -61, 0.040), float3(-139, 83, 0.045), float3(37, 211, 0.045)
    };

    float2 slope = 0;
    float roughness = 0.004;

    for (uint i = 0; i < 6; i++)
    {
        float2 frequency = waves[i].xy * (6.2831853 / patternSize);
        float visible = saturate(1.5 - footprint * length(frequency));

        slope += normalize(frequency) * (waves[i].z * visible * cos(dot(position, frequency)));
        roughness += waves[i].z * waves[i].z * (1 - visible * visible);
    }

    return float4(normalize(float3(-slope.x, 1, -slope.y)), roughness);
}

// The share of the waves that is not hidden behind others, for light or a view at the given angle to the normal.
float GetVisibleWaves(float cosine, float roughness)
{
    return 2 * cosine / (cosine + sqrt(roughness + (1 - roughness) * cosine * cosine));
}

// The path of the moon on the water.
float GetGlitter(float3 normal, float3 toCamera, float3 toMoon, float roughness)
{
    float3 halfway = normalize(toCamera + toMoon);
    float cosine = max(dot(normal, halfway), 1e-3);
    float squaredCosine = cosine * cosine;
    float facets = exp((squaredCosine - 1) / (squaredCosine * roughness)) /
                   (3.14159 * roughness * squaredCosine * squaredCosine);
    float reflectance = 0.02 + 0.98 * pow(1 - saturate(dot(toCamera, halfway)), 5);

    float viewCosine = max(dot(normal, toCamera), 1e-3);
    float visible = GetVisibleWaves(viewCosine, roughness) *
                    GetVisibleWaves(max(dot(normal, toMoon), 1e-3), roughness);

    return facets * reflectance * visible / (4 * viewCosine);
}

float4 FragmentMain(VertexOutput input) : SV_Target
{
    static const float3 waterColor = float3(0.0008, 0.0018, 0.003);
    static const float3 landColor = float3(0.0015, 0.0018, 0.0025);

    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];
    float3 position = input.CameraOffset;
    float distance = length(position);
    float3 toCamera = -position / distance;

    float2 pattern = position.xz + view.FogPatternPosition.xz;
    float4 waves = GetWaves(pattern, length(fwidth(position.xz)));
    float3 normal = waves.xyz;
    float3 reflected = reflect(-toCamera, normal);
    reflected.y = abs(reflected.y);

    float reflectance = 0.02 + 0.98 * pow(1 - saturate(dot(normal, toCamera)), 5);
    float3 color = lerp(waterColor, GetSkyColor(view, reflected), reflectance);

    // Its reflection is much brighter than the sky and has to vanish in the haze before the horizon.
    float glitter = GetGlitter(normal, toCamera, view.MoonDirection, waves.w);
    color += view.MoonColor * (glitter * exp(-distance / GlitterDistance));

    // The land below the city begins at a winding shore.
    float2 fromCity = position.xz - view.CityPosition.xz;
    float shore = ShoreDistance + 90 * sin(fromCity.x / 310) + 50 * sin(fromCity.x / 130 + 1);
    float land = view.CityBrightness > 0 ? smoothstep(20, -20, fromCity.y - shore) : 0;
    color = lerp(color, landColor, land);

    // The haze has the color of the sky at the horizon, so that there is no edge.
    float3 horizon = GetSkyColor(view, normalize(float3(position.x, 0, position.z)));
    color = lerp(horizon, color, exp(-distance / HazeDistance));

    return float4(ApplyFog(view, color, position, input.Position.xy), 1);
}
