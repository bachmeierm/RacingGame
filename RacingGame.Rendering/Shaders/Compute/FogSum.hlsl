#include "../Fog.hlsli"

// Must match FogRenderer.cs.
struct Constants
{
    uint Light;
    uint Target;
    float Range;
};

[[vk::push_constant]] Constants constants;

// Goes from the camera into the distance. Every cell stores the light that all cells up to its far side send to the
// camera, and the share of the light that passes through them.
[numthreads(8, 8, 1)]
void ComputeMain(uint3 id : SV_DispatchThreadID)
{
    RWTexture3D<float4> target = Volumes[constants.Target];
    uint3 size;
    target.GetDimensions(size.x, size.y, size.z);

    if (any(id.xy >= size.xy))
    {
        return;
    }

    float3 sum = 0;
    float transmittance = 1;
    float previousDepth = 0;

    for (uint z = 0; z < size.z; z++)
    {
        float4 cell = VolumeTextures[constants.Light].Load(int4(id.xy, z, 0));
        float depth = GetFogDepth((z + 1.0) / size.z, constants.Range);
        float passing = exp(-cell.a * (depth - previousDepth));

        sum += cell.rgb * ((1 - passing) * transmittance);
        transmittance *= passing;
        previousDepth = depth;

        target[uint3(id.xy, z)] = float4(sum, transmittance);
    }
}
