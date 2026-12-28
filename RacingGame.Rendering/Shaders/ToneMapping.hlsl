#include "Bindless.hlsli"
#include "Fullscreen.hlsli"

// Must match PostProcessRenderer.cs.
struct Constants
{
    uint Scene;
    uint Bloom;
    uint Sampler;
    float Exposure;
    float BloomStrength;
};

[[vk::push_constant]] Constants constants;

// The filmic curve of ACES as fitted by Stephen Hill: deep shadows, strong contrast, and very bright colors turn white.
float3 ApplyFilmicCurve(float3 color)
{
    static const float3x3 toCurve =
    {
        0.59719, 0.35458, 0.04823,
        0.07600, 0.90834, 0.01566,
        0.02840, 0.13383, 0.83777
    };

    static const float3x3 fromCurve =
    {
        1.60475, -0.53108, -0.07367,
        -0.10208, 1.10813, -0.00605,
        -0.00327, -0.07276, 1.07602
    };

    color = mul(toCurve, color);
    color = (color * (color + 0.0245786) - 0.000090537) / (color * (0.983729 * color + 0.4329510) + 0.238081);

    return saturate(mul(fromCurve, color));
}

float3 ToSrgb(float3 color)
{
    return select(color <= 0.0031308, color * 12.92, 1.055 * pow(color, 1 / 2.4) - 0.055);
}

float3 ToLinear(float3 color)
{
    return select(color <= 0.04045, color / 12.92, pow((color + 0.055) / 1.055, 2.4));
}

// Differs from pixel to pixel, from 0 to 1. Interleaved gradient noise by Jorge Jimenez.
float GetNoise(float2 pixel)
{
    return frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715))));
}

float4 FragmentMain(FullscreenOutput input) : SV_Target
{
    float3 scene = Textures[constants.Scene].Load(int3(input.Position.xy, 0)).rgb;
    float3 bloom = Textures[constants.Bloom].Sample(Samplers[constants.Sampler], input.TextureCoordinate).rgb;
    float3 color = ApplyFilmicCurve(scene * constants.Exposure + bloom * constants.BloomStrength);

    // Dark gradients would show steps with 8 bits. Noise of one step hides them. The steps are even in sRGB, while the
    // target expects linear colors.
    color = ToSrgb(color) + (GetNoise(input.Position.xy) - 0.5) / 255;

    return float4(ToLinear(saturate(color)), 1);
}
