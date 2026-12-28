#include "Bindless.hlsli"
#include "Fullscreen.hlsli"

// Must match PostProcessRenderer.cs.
struct Constants
{
    uint Source;
    uint Sampler;
    uint IsFirst;
    float Exposure;
    float Threshold;
};

[[vk::push_constant]] Constants constants;

float GetLuminance(float3 color)
{
    return dot(color, float3(0.2126, 0.7152, 0.0722));
}

float3 Sample(float2 position)
{
    return Textures[constants.Source].Sample(Samplers[constants.Sampler], position).rgb;
}

// The average of a group of samples. In the first pass, very bright groups count less. Otherwise a spark that is
// smaller than a pixel would make the whole glow flicker.
float4 Weigh(float3 color, float weight)
{
    weight /= constants.IsFirst ? 1 + GetLuminance(color) * constants.Exposure : 1;
    return float4(color * weight, weight);
}

// Keeps only what is brighter than the threshold. The transition begins at half of it.
float3 ApplyThreshold(float3 color)
{
    float luminance = GetLuminance(color);
    float knee = constants.Threshold * 0.5;
    float soft = clamp(luminance - constants.Threshold + knee, 0, 2 * knee);
    float kept = max(soft * soft / max(4 * knee, 1e-4), luminance - constants.Threshold);

    return color * (kept / max(luminance, 1e-4));
}

// Halves the size with 13 samples in five overlapping groups of four, which keeps small lights stable while they move.
// Published by Jorge Jimenez, "Next Generation Post Processing in Call of Duty: Advanced Warfare", SIGGRAPH 2014.
float4 FragmentMain(FullscreenOutput input) : SV_Target
{
    float2 size;
    Textures[constants.Source].GetDimensions(size.x, size.y);
    float2 texel = 1 / size;
    float2 center = input.TextureCoordinate;

    float3 rows[3][3];

    for (int y = 0; y < 3; y++)
    {
        for (int x = 0; x < 3; x++)
        {
            rows[y][x] = Sample(center + float2(x - 1, y - 1) * 2 * texel);
        }
    }

    float3 inner = Sample(center + float2(-1, -1) * texel) + Sample(center + float2(1, -1) * texel) +
                   Sample(center + float2(-1, 1) * texel) + Sample(center + float2(1, 1) * texel);

    float4 sum = Weigh(inner / 4, 0.5);

    for (int j = 0; j < 2; j++)
    {
        for (int i = 0; i < 2; i++)
        {
            sum += Weigh((rows[j][i] + rows[j][i + 1] + rows[j + 1][i] + rows[j + 1][i + 1]) / 4, 0.125);
        }
    }

    float3 color = sum.rgb / sum.a;

    if (constants.IsFirst)
    {
        color = ApplyThreshold(color * constants.Exposure);
    }

    return float4(color, 1);
}
