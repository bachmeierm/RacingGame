#include "../Fog.hlsli"
#include "../Lighting.hlsli"
#include "../Noise.hlsli"

// Must match FogRenderer.cs.
struct Constants
{
    uint ViewBuffer;
    uint ViewIndex;
    uint Target;
};

[[vk::push_constant]] Constants constants;

// The pattern repeats after 64 cells of 20 m, which is PatternSize in FogRenderer.cs.
static const float CloudSize = 20;
static const uint CloudCells = 64;

// From 0 between the clouds to 2 inside of them, on average about 1.
float GetClouds(ViewConstants view, float3 position)
{
    // The offset keeps the numbers positive in front of all sides of the camera.
    float3 cell = (position + view.FogPatternPosition) / CloudSize + CloudCells;
    float noise = GetNoise(cell, CloudCells) * 0.65 + GetNoise(cell * 2, CloudCells * 2) * 0.35;

    return 2 * smoothstep(0.25, 0.75, noise);
}

// Stores the arriving light and the density of every cell.
[numthreads(8, 8, 1)]
void ComputeMain(uint3 cell : SV_DispatchThreadID)
{
    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];
    RWTexture3D<float4> target = Volumes[constants.Target];
    float3 size;
    target.GetDimensions(size.x, size.y, size.z);

    if (any(cell >= uint3(size)))
    {
        return;
    }

    float3 middle = (cell + 0.5) / size;
    float2 corner = float2(middle.x * 2 - 1, 1 - middle.y * 2);
    float3 ray = view.Forward + view.Right * corner.x + view.Up * corner.y;
    float3 position = ray * GetFogDepth(middle.z, view.FogRange);

    float clouds = lerp(1, GetClouds(view, position), view.Fog.Patchiness);
    float density = GetFogDensity(view, view.GroundPosition.y + position.y) * clouds;

    float3 light = GetNightGlow(view, normalize(ray), GetMoonVisibility(view, position, 0));

    LampList lamps = GetLamps(view, position);

    for (uint i = 0; i < lamps.GetCount(); i++)
    {
        SpotLight lamp = GetLamp(view, lamps, i);
        float3 toLight;
        float3 arriving = GetArrivingLight(lamp, position, toLight);

        if (i == 0 && lamps.MovingCount > 0 && any(arriving > 0))
        {
            arriving *= GetLampVisibility(view, position, 0, toLight, length(lamp.Position - position));
        }

        light += arriving * view.Fog.LampBrightness;
    }

    target[cell] = float4(light, density);
}
