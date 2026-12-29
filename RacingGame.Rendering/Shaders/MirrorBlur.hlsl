#include "Bindless.hlsli"
#include "Fullscreen.hlsli"

// Must match MirrorRenderer.cs.
struct Constants
{
    uint Source;
    uint Sampler;
};

[[vk::push_constant]] Constants constants;

// Shrinks the picture and blurs it mostly in vertical direction, like rough wet ground does.
float4 FragmentMain(FullscreenOutput input) : SV_Target
{
    static const int reach = 5;

    float2 size;
    Textures[constants.Source].GetDimensions(size.x, size.y);

    float3 sum = 0;
    float weights = 0;

    for (int y = -reach; y <= reach; y++)
    {
        float weight = exp(-3.0 * y * y / (reach * reach));

        for (int x = -1; x <= 1; x += 2)
        {
            // Every sample is the average of four texels.
            float2 place = input.TextureCoordinate + float2(x, y * 2) / size;
            float3 color = Textures[constants.Source].SampleLevel(Samplers[constants.Sampler], place, 0).rgb;

            // Tiny bright lamps count less. Otherwise they would flicker while the camera moves.
            float share = weight / (1 + max(color.r, max(color.g, color.b)));
            sum += color * share;
            weights += share;
        }
    }

    return float4(sum / weights, 1);
}
