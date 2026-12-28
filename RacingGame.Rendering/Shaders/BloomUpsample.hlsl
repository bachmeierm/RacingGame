#include "Bindless.hlsli"
#include "Fullscreen.hlsli"

// Must match PostProcessRenderer.cs.
struct Constants
{
    uint Source;
    uint Sampler;
    float Spread;
};

[[vk::push_constant]] Constants constants;

// Enlarges a level with a smooth filter of 3 x 3 samples. Alpha blending mixes it with the next larger level.
float4 FragmentMain(FullscreenOutput input) : SV_Target
{
    static const float weights[3] = { 0.25, 0.5, 0.25 };

    float2 size;
    Textures[constants.Source].GetDimensions(size.x, size.y);

    float3 color = 0;

    for (int y = 0; y < 3; y++)
    {
        for (int x = 0; x < 3; x++)
        {
            float2 position = input.TextureCoordinate + float2(x - 1, y - 1) / size;
            color += Textures[constants.Source].Sample(Samplers[constants.Sampler], position).rgb *
                     (weights[x] * weights[y]);
        }
    }

    return float4(color, constants.Spread);
}
