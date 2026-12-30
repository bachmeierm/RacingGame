#include "Asphalt.hlsli"
#include "Bands.hlsli"
#include "Fog.hlsli"
#include "Lighting.hlsli"
#include "Noise.hlsli"
#include "WetGround.hlsli"

// Must match StreetMaterial.cs.
static const uint Lanes = 0;
static const uint Junction = 1;
static const uint Curb = 2;
static const uint Sidewalk = 3;
static const uint CountryLanes = 4;
static const uint CountryCurve = 5;
static const uint CountryHatching = 6;

// Must match StreetArrows.cs. The ones for the end of a street follow those for its start.
static const uint ArrowLeft = 1;
static const uint ArrowAhead = 2;
static const uint ArrowRight = 4;
static const uint ArrowBits = 3;

// Must match StreetVertex.cs.
struct Vertex
{
    float3 Position;
    float3 Normal;
    float Across;
    float Along;
    float Width;
    float Length;
    uint Material;
    uint Asphalt;
    uint Arrows;
};

// Must match MeshRenderer.cs.
struct Constants
{
    uint ViewBuffer;
    uint ViewIndex;
    uint VertexBuffer;
    uint HasGrid;
    float3 Position;
};

[[vk::binding(BufferBinding, 0)]] StructuredBuffer<Vertex> VertexBuffers[];
[[vk::push_constant]] Constants constants;

struct VertexOutput
{
    float4 Position : SV_Position;
    float3 Normal : NORMAL;
    float3 CameraOffset : TEXCOORD0;
    float2 PatternPosition : TEXCOORD1;
    float2 Place : TEXCOORD2;
    nointerpolation float2 Size : TEXCOORD3;

    // The width of country roads changes along the way. In the city, only the exact value decides about the lanes.
    float CountryWidth : TEXCOORD4;
    nointerpolation uint Material : MATERIAL;
    nointerpolation uint Asphalt : ASPHALT;
    nointerpolation uint Arrows : ARROWS;
};

VertexOutput VertexMain(uint vertexId : SV_VertexID)
{
    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];
    Vertex vertex = VertexBuffers[constants.VertexBuffer][vertexId];
    float3 position = constants.Position + vertex.Position;

    VertexOutput output;
    output.Position = mul(view.ViewProjection, float4(position, 1));
    output.Normal = vertex.Normal;
    output.CameraOffset = position;
    output.PatternPosition = position.xz + view.GroundPosition.xz;
    output.Place = float2(vertex.Across, vertex.Along);
    output.Size = float2(vertex.Width, vertex.Length);
    output.CountryWidth = vertex.Width;
    output.Material = vertex.Material;
    output.Asphalt = vertex.Asphalt;
    output.Arrows = vertex.Arrows;

    return output;
}

// The number of lanes for each direction. The same rule as in RoadMap.cs.
float GetLaneCount(float width)
{
    static const float minLaneWidth = 3.3;

    return max(floor(width / 2 / minLaneWidth), 1);
}

// A triangle whose tip points along the first axis.
float GetArrowHead(float2 place, float size, float halfWidth, float2 footprint)
{
    float share = saturate(place.x / size);
    return GetBand(place.x, 0, size, footprint.x) * GetBand(abs(place.y), -1, halfWidth * (1 - share), footprint.y);
}

// An arrow in the middle of a lane. The place is the distance to the right of the middle and the one from its foot.
float GetArrow(float2 place, uint directions, float2 footprint)
{
    static const float halfShaft = 0.08;
    static const float branchHeight = 2.2;
    static const float branchHalfHeight = 0.2;
    static const float branchLength = 0.35;

    bool isAhead = directions & ArrowAhead;
    float result = GetBand(abs(place.x), -1, halfShaft, footprint.x) *
        GetBand(place.y, 0, isAhead ? 3.6 : branchHeight + branchHalfHeight, footprint.y);

    if (isAhead)
    {
        result = max(result, GetArrowHead(place.yx - float2(3.6, 0), 1.4, 0.32, footprint.yx));
    }

    for (int side = -1; side <= 1; side += 2)
    {
        if (directions & (side < 0 ? ArrowLeft : ArrowRight))
        {
            float2 branch = float2(place.x * side, place.y - branchHeight);
            result = max(result, GetBand(branch.x, 0, branchLength, footprint.x) *
                GetBand(abs(branch.y), -1, branchHalfHeight, footprint.y));
            result = max(result, GetArrowHead(branch - float2(branchLength, 0), 0.4, 0.75, footprint));
        }
    }

    return result;
}

float GetMarkings(float2 place, float width, float streetLength, uint arrows)
{
    static const float lineWidth = 0.12;

    // Before a junction, nobody may change the lane.
    static const float solidLength = 24;
    static const float arrowDistance = 11;

    float2 footprint = max(fwidth(place), 1e-4);
    float across = place.x;
    float toEnd = min(place.y, streetLength - place.y);

    // Alleys have no markings at all.
    if (width < 9)
    {
        return 0;
    }

    float lanesPerDirection = GetLaneCount(width);
    float laneWidth = width / 2 / lanesPerDirection;
    float dashes = max(GetBands(place.y, 0, 3, 9, footprint.y), GetBand(toEnd, -1, solidLength, footprint.y));

    // Wide streets have a double line in the middle.
    float markings = lanesPerDirection > 1
        ? GetBand(abs(across), 0.1, 0.1 + lineWidth, footprint.x)
        : GetBand(across, -lineWidth / 2, lineWidth / 2, footprint.x) * dashes;

    if (lanesPerDirection > 1 && abs(across) > laneWidth / 2)
    {
        float toLine = abs(across) - laneWidth * clamp(round(abs(across) / laneWidth), 1, lanesPerDirection - 1);
        markings = max(markings, GetBand(toLine, -lineWidth / 2, lineWidth / 2, footprint.x) * dashes);
    }

    // Wide streets also have a line beside the curb.
    if (lanesPerDirection > 1)
    {
        markings = max(markings, GetBand(width / 2 - abs(across), 0.3, 0.3 + lineWidth, footprint.x));
    }

    // At both ends, there is a line where cars stop and a crosswalk behind it.
    markings *= GetBand(toEnd, 5, 1e6, footprint.y);
    bool isIncoming = (place.y > streetLength / 2) == (across > 0);
    markings = max(markings, isIncoming ? GetBand(toEnd, 4.6, 5, footprint.y) : 0);

    if (isIncoming && lanesPerDirection > 1 && toEnd < solidLength)
    {
        uint directions = (place.y > streetLength / 2 ? arrows >> ArrowBits : arrows) & 7;
        float lane = floor(abs(across) / laneWidth);

        // Cars leave to the left from the inner lane and to the right from the outer one.
        uint allowed = lane == 0 ? ArrowLeft | ArrowAhead : ArrowRight | ArrowAhead;
        directions = (directions & allowed) != 0 ? directions & allowed : directions;
        float2 arrow = float2(abs(across) - (lane + 0.5) * laneWidth, arrowDistance + 5 - toEnd);
        markings = max(markings, GetArrow(arrow, directions, footprint));
    }

    float isInside = GetBand(abs(across), 0, width / 2 - 0.4, footprint.x);
    float crosswalk = GetBand(toEnd, 1, 3.8, footprint.y) * GetBands(across, 0.25, 0.75, 1, footprint.x);

    return max(markings * GetBand(abs(across), 0, width / 2, footprint.x), crosswalk * isInside);
}

float GetCountryMarkings(float2 place, float width, uint material)
{
    static const float lineWidth = 0.15;
    static const float edgeDistance = 0.4;

    float2 footprint = max(fwidth(place), 1e-4);

    if (material == CountryHatching)
    {
        // The lines lead back to the lanes with an angle of 45 degrees.
        float diagonal = abs(place.x) + place.y;
        return GetBands(diagonal, 0, 0.8, 2.5, max(fwidth(diagonal), 1e-4));
    }

    float edges = GetBand(width / 2 - abs(place.x), edgeDistance, edgeDistance + lineWidth, footprint.x);
    float middle = material == CountryCurve
        ? GetBand(abs(place.x), 0.09, 0.09 + lineWidth, footprint.x)
        : GetBand(place.x, -lineWidth / 2, lineWidth / 2, footprint.x) * GetBands(place.y, 0, 3, 9, footprint.y);

    return max(edges, middle);
}

float3 GetColor(VertexOutput input)
{
    static const float3 curbColor = float3(0.2, 0.2, 0.2);
    static const float3 sidewalkColor = float3(0.115, 0.112, 0.108);
    static const float3 markingColor = float3(0.55, 0.55, 0.52);
    static const float patternOffset = 1024;

    // Large spots, because small ones would flicker.
    float spots = GetNoise(float3((input.PatternPosition + patternOffset) * 0.25, 0.5), 512);

    if (input.Material == Curb)
    {
        return curbColor;
    }

    if (input.Material == Sidewalk)
    {
        // The joints between the slabs.
        float2 footprint = max(fwidth(input.PatternPosition), 1e-4);
        float joints = max(
            GetBands(input.PatternPosition.x, -0.012, 0.012, 1, footprint.x),
            GetBands(input.PatternPosition.y, -0.012, 0.012, 1, footprint.y));

        return sidewalkColor * (0.8 + 0.4 * spots) * (1 - 0.5 * joints);
    }

    float3 color = GetAsphaltColor(input.Asphalt) * (0.8 + 0.4 * spots);

    if (input.Material == Lanes)
    {
        float laneWidth = input.Size.x / 2 / GetLaneCount(input.Size.x);

        // No two streets have the same length, so it makes each of them look different.
        color = AddRepairs(color, input.Asphalt, input.Place, asuint(input.Size.y), laneWidth);
        color = AddCover(color, input.Place, asuint(input.Size.y), laneWidth);
        color *= 1 - 0.12 * GetTireTracks(input.Place.x, laneWidth);
        float markings = GetMarkings(input.Place, input.Size.x, input.Size.y, input.Arrows);
        color = lerp(color, markingColor, markings * GetPaint(input.Asphalt, input.PatternPosition));
    }
    else if (input.Material >= CountryLanes)
    {
        float laneWidth = input.Size.x / 2;
        color = AddRepairs(color, input.Asphalt, input.Place, asuint(input.Size.y), laneWidth);
        color *= 1 - 0.12 * GetTireTracks(input.Place.x, laneWidth);
        float markings = GetCountryMarkings(input.Place, input.CountryWidth, input.Material);
        color = lerp(color, markingColor, markings * GetPaint(input.Asphalt, input.PatternPosition));
    }

    // Cracks also run through the paint.
    return color * (1 - 0.75 * GetCracks(input.Asphalt, input.PatternPosition));
}

float4 FragmentMain(VertexOutput input) : SV_Target
{
    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];
    static const float sidewalkWetness = 0.45;

    float3 normal = normalize(input.Normal);
    float wetness = input.Material == Curb || input.Material == Sidewalk ? sidewalkWetness : 1;
    float3 color = ShadeSurface(view, GetColor(input), normal, input.CameraOffset);

    if (input.Material < CountryLanes)
    {
        color = AddWater(view, color, normal, input.CameraOffset, input.PatternPosition, wetness);
    }

    return float4(ApplyFog(view, color, input.CameraOffset, input.Position.xy), 1);
}
