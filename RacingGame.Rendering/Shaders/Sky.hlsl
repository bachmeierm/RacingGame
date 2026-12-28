#include "Fog.hlsli"
#include "Noise.hlsli"
#include "Sky.hlsli"

// Must match SkyRenderer.cs.
struct Constants
{
    uint ViewBuffer;
    uint ViewIndex;
};

[[vk::push_constant]] Constants constants;

struct VertexOutput
{
    float4 Position : SV_Position;
    float3 Direction : DIRECTION;
};

// One triangle that covers the whole picture.
VertexOutput VertexMain(uint vertexId : SV_VertexID)
{
    // Not quite infinitely far away, because the empty depth buffer already is.
    static const float depth = 1e-9;

    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];
    float2 corner = float2((vertexId << 1) & 2, vertexId & 2) * 2 - 1;

    VertexOutput output;
    output.Position = float4(corner, depth, 1);
    output.Direction = view.Forward + view.Right * corner.x + view.Up * corner.y;

    return output;
}

// The brightness and the opacity of the moon. It is twice as large as the real one, which looks tiny in a wide view.
float2 GetMoon(ViewConstants view, float3 direction, float pixelAngle)
{
    static const float radius = 0.0095;

    float3 offset = direction - view.MoonDirection;
    float distance = length(offset);
    float opacity = smoothstep(radius + pixelAngle, radius - pixelAngle, distance);

    // Dark plains on a bright surface.
    float3 surface = offset / radius * 1.6 + 8;
    float plains = GetNoise(surface, 64) * 0.7 + GetNoise(surface * 2, 64) * 0.3;

    return float2(lerp(0.45, 1, smoothstep(0.35, 0.6, plains)), opacity);
}

// A star in some of the cells through which the sphere of the sky passes.
float GetStars(float3 direction, float pixelAngle)
{
    static const float scale = 90;
    static const uint cells = 256;

    float3 position = direction * scale + cells / 2;
    uint3 cell = uint3(floor(position));
    float chance = GetRandom(cell, cells);

    if (chance < 0.93)
    {
        return 0;
    }

    float3 star = cell + 0.25 + 0.5 * float3(
        GetRandom(cell + uint3(17, 0, 0), cells), GetRandom(cell + uint3(0, 31, 0), cells),
        GetRandom(cell + uint3(0, 0, 47), cells));

    // At least as large as a pixel, otherwise stars would flicker while the camera turns.
    float radius = max(pixelAngle * scale * 1.3, 0.05);
    float falloff = saturate(1 - length(position - star) / radius);
    float brightness = (chance - 0.93) / 0.07;

    return falloff * falloff * brightness * brightness * brightness;
}

float4 FragmentMain(VertexOutput input) : SV_Target
{
    static const float moonBrightness = 2.5;

    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];
    float3 direction = normalize(input.Direction);
    float pixelAngle = 2 * length(view.Up) * view.PixelSize.y;

    // Haze hides the stars close to the horizon.
    float3 color = GetSkyColor(view, direction);
    color += float3(0.75, 0.85, 1) * (GetStars(direction, pixelAngle) * smoothstep(0.03, 0.3, direction.y));

    float2 moon = GetMoon(view, direction, pixelAngle);
    color = lerp(color, view.MoonColor * (moon.x * moonBrightness), moon.y);

    return float4(ApplyFog(view, color, direction * FogEnd, input.Position.xy), 1);
}
