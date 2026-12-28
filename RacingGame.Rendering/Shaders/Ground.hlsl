#include "Lighting.hlsli"
#include "View.hlsli"

// Must match GroundRenderer.cs.
struct Constants
{
    uint ViewBuffer;
    uint ViewIndex;
};

[[vk::push_constant]] Constants constants;

static const float Extent = 2000;
static const float FadeDistance = 400;

// Both must divide CameraView.GroundPatternSize.
static const float SmallCell = 1;
static const float LargeCell = 10;

struct VertexOutput
{
    float4 Position : SV_Position;
    float2 PatternPosition : TEXCOORD0;
    float3 CameraOffset : TEXCOORD1;
};

VertexOutput VertexMain(uint vertexId : SV_VertexID)
{
    static const float2 corners[6] =
    {
        float2(-1, -1), float2(-1, 1), float2(1, 1),
        float2(-1, -1), float2(1, 1), float2(1, -1)
    };

    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];

    // The plane follows the camera, only its pattern stays in place.
    float2 offset = corners[vertexId] * Extent;
    float3 position = float3(offset.x, -view.GroundPosition.y, offset.y);

    VertexOutput output;
    output.Position = mul(view.ViewProjection, float4(position, 1));
    output.PatternPosition = offset + view.GroundPosition.xz;
    output.CameraOffset = position;

    return output;
}

// The share of the pixel that is covered by grid lines. Fades to the average brightness where lines get thinner than
// a pixel, which prevents flickering in the distance.
float GetLineCoverage(float2 position, float cellSize, float lineWidth)
{
    float2 cell = position / cellSize;
    float2 width = lineWidth / cellSize;
    float2 footprint = fwidth(cell);
    float2 drawWidth = clamp(width, footprint, 0.5);
    float2 distance = abs(frac(cell - 0.5) - 0.5);
    float2 coverage = 1 - smoothstep(drawWidth - footprint, drawWidth + footprint, distance * 2);

    coverage *= saturate(width / drawWidth);
    coverage = lerp(coverage, width, saturate(footprint * 2 - 1));

    return max(coverage.x, coverage.y);
}

float4 FragmentMain(VertexOutput input) : SV_Target
{
    float smallLines = GetLineCoverage(input.PatternPosition, SmallCell, 0.02);
    float largeLines = GetLineCoverage(input.PatternPosition, LargeCell, 0.08);

    float3 color = float3(0.035, 0.04, 0.05);
    color = lerp(color, float3(0.10, 0.12, 0.16), smallLines);
    color = lerp(color, float3(0.05, 0.55, 0.75), largeLines);
    color = ShadeSurface(color, float3(0, 1, 0));

    float fade = exp(-length(input.CameraOffset) / FadeDistance);

    return float4(lerp(NightSkyColor, color, fade), 1);
}
