#include "../Fog.hlsli"
#include "../Lighting.hlsli"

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

float GetRandom(uint3 cell, uint cells)
{
    cell %= cells;

    // Mixes the bits of the three numbers. The factors are large primes.
    uint value = cell.x * 73856093u ^ cell.y * 19349663u ^ cell.z * 83492791u;
    value = (value ^ (value >> 13)) * 1274126177u;

    return ((value ^ (value >> 16)) & 0xFFFF) / 65535.0;
}

float GetNoise(float3 position, uint cells)
{
    uint3 cell = uint3(floor(position));
    float3 weight = smoothstep(0, 1, frac(position));

    float4 corners = float4(
        lerp(GetRandom(cell, cells), GetRandom(cell + uint3(0, 0, 1), cells), weight.z),
        lerp(GetRandom(cell + uint3(1, 0, 0), cells), GetRandom(cell + uint3(1, 0, 1), cells), weight.z),
        lerp(GetRandom(cell + uint3(0, 1, 0), cells), GetRandom(cell + uint3(0, 1, 1), cells), weight.z),
        lerp(GetRandom(cell + uint3(1, 1, 0), cells), GetRandom(cell + uint3(1, 1, 1), cells), weight.z));

    float2 rows = lerp(corners.xz, corners.yw, weight.x);
    return lerp(rows.x, rows.y, weight.y);
}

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

    for (uint i = 0; i < view.LightCount; i++)
    {
        SpotLight lamp = LightBuffers[view.LightBuffer][view.FirstLight + i];
        float3 toLight;
        float3 arriving = GetArrivingLight(lamp, position, toLight);

        if (i == 0 && any(arriving > 0))
        {
            arriving *= GetLampVisibility(view, position, 0, toLight, length(lamp.Position - position));
        }

        light += arriving * view.Fog.LampBrightness;
    }

    target[cell] = float4(light, density);
}
