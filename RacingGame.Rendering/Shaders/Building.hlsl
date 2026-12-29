#include "Bands.hlsli"
#include "Fog.hlsli"
#include "Lighting.hlsli"
#include "Noise.hlsli"

// Must match BuildingSurface.cs.
static const uint Plain = 0;
static const uint TowerFacade = 1;
static const uint HouseFacade = 2;
static const uint HotelFacade = 3;
static const uint HallFacade = 4;
static const uint Container = 5;
static const uint VillaFacade = 6;
static const uint Tiles = 7;
static const uint Sign = 8;
static const uint Lattice = 9;
static const uint Glow = 10;
static const uint ShopHouseFacade = 11;
static const uint CollegeFacade = 12;
static const uint Paper = 13;
static const uint OrnamentSign = 14;

// Must match BuildingVertex.cs.
struct Vertex
{
    float3 Position;
    float3 Normal;
    float3 Color;
    float2 Place;
    float2 Size;
    uint Surface;
    uint Seed;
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
    // Decoration 18 is Invariant: Both passes over the buildings have to get exactly the same depth.
    [[vk::ext_decorate(18)]] precise float4 Position : SV_Position;
    float3 Normal : NORMAL;
    float3 Color : COLOR;
    float3 CameraOffset : TEXCOORD0;
    float2 Place : TEXCOORD1;
    nointerpolation float2 Size : TEXCOORD2;
    nointerpolation uint Surface : SURFACE;
    nointerpolation uint Seed : SEED;
};

VertexOutput VertexMain(uint vertexId : SV_VertexID)
{
    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];
    Vertex vertex = VertexBuffers[constants.VertexBuffer][vertexId];
    float3 position = constants.Position + vertex.Position;

    VertexOutput output;
    output.Position = mul(view.ViewProjection, float4(position, 1));
    output.Normal = vertex.Normal;
    output.Color = vertex.Color;
    output.CameraOffset = position;
    output.Place = vertex.Place;
    output.Size = vertex.Size;
    output.Surface = vertex.Surface;
    output.Seed = vertex.Seed;

    return output;
}

// Windows that repeat along a wall. All lengths are in meters.
struct Windows
{
    // The size of a cell with one window. The width is adjusted, so that a whole number of cells fits.
    float2 Cell;

    // The window inside of the cell.
    float2 From;
    float2 To;

    // The height of the ground floor, which looks different.
    float GroundFloor;

    // The share of the windows with light behind them.
    float LitShare;
    float3 Light;
};

Windows GetWindows(uint surface, uint seed)
{
    static const float3 warm = float3(1, 0.62, 0.3);
    static const float3 neutral = float3(1, 0.85, 0.62);
    static const float3 cold = float3(0.62, 0.8, 1);

    Windows windows;
    float variant = GetRandom(uint3(seed & 0xFFF, 11, 3), 4096);

    switch (surface)
    {
        case TowerFacade:
            // Bands of glass, single windows or tall panes.
            windows.Cell = variant < 0.35 ? float2(6, 3.5) : variant < 0.7 ? float2(2.6, 3.4) : float2(1.8, 3.8);
            windows.From = variant < 0.35 ? float2(0.08, 1) : variant < 0.7 ? float2(0.5, 0.9) : float2(0.15, 0.3);
            windows.To = variant < 0.35 ? float2(5.92, 2.9) : variant < 0.7 ? float2(2.1, 2.7) : float2(1.65, 3.5);
            windows.GroundFloor = 5;
            windows.LitShare = 0.12 + 0.22 * frac(variant * 7);
            windows.Light = lerp(neutral, cold, step(0.5, frac(variant * 13))) * 0.55;
            break;

        case HouseFacade:
            // Single windows, tall and narrow ones, or wide ones.
            windows.Cell = float2(variant < 0.4 ? 2.5 : variant < 0.7 ? 1.9 : 3.4, 3.1);
            windows.From = variant < 0.4 ? float2(0.8, 0.9) : variant < 0.7 ? float2(0.55, 0.5) : float2(0.8, 1);
            windows.To = variant < 0.4 ? float2(1.7, 2.4) : variant < 0.7 ? float2(1.35, 2.6) : float2(2.6, 2.3);
            windows.GroundFloor = 3.4;
            windows.LitShare = 0.28;
            windows.Light = warm * 0.6;
            break;

        case ShopHouseFacade:
            // Rows of narrow windows behind which nearly everybody is awake.
            windows.Cell = float2(variant < 0.5 ? 1.5 : 2.3, 3.1);
            windows.From = variant < 0.5 ? float2(0.2, 0.9) : float2(0.35, 0.8);
            windows.To = variant < 0.5 ? float2(1.3, 2.5) : float2(1.95, 2.4);
            windows.GroundFloor = 5;
            windows.LitShare = 0.42;
            windows.Light = lerp(warm, float3(1, 0.4, 0.18), step(0.6, frac(variant * 9))) * 0.6;
            break;

        case CollegeFacade:
            windows.Cell = float2(3.2, 4.2);
            windows.From = float2(0.9, 1);
            windows.To = float2(2.3, 3.5);
            windows.GroundFloor = 0;
            windows.LitShare = 0.22;
            windows.Light = neutral * 0.55;
            break;

        case HotelFacade:
            windows.Cell = float2(4, 3.3);
            windows.From = float2(0.4, 0.15);
            windows.To = float2(3.6, 2.5);
            windows.GroundFloor = 4.5;
            windows.LitShare = 0.4;
            windows.Light = neutral * 0.55;
            break;

        case VillaFacade:
            windows.Cell = float2(4.2, 3);
            windows.From = float2(0.7, 0.5);
            windows.To = float2(3.5, 2.5);
            windows.GroundFloor = 0;
            windows.LitShare = 0.35;
            windows.Light = warm * 0.5;
            break;

        default:
            // Narrow windows below the roof of a hall.
            windows.Cell = float2(5, 1000);
            windows.From = float2(0.3, 6);
            windows.To = float2(4.7, 7);
            windows.GroundFloor = 0;
            windows.LitShare = 0.3;
            windows.Light = cold * 0.4;
            break;
    }

    return windows;
}

// Adds the windows of the upper floors.
void AddWindows(Windows windows, VertexOutput input, float2 footprint, inout float3 color, inout float3 emission)
{
    static const float3 glassColor = float3(0.012, 0.016, 0.022);

    float columns = max(floor(input.Size.x / windows.Cell.x), 1);
    float cellWidth = input.Size.x / columns;
    float stretch = cellWidth / windows.Cell.x;
    float height = input.Place.y - windows.GroundFloor;
    float2 cell = float2(floor(input.Place.x / cellWidth), floor(height / windows.Cell.y));

    // No windows are cut off at the top.
    bool isInside = height > 0 && (cell.y + 1) * windows.Cell.y + windows.GroundFloor <= input.Size.y + 0.3;
    float coverage =
        GetBands(input.Place.x, windows.From.x * stretch, windows.To.x * stretch, cellWidth, footprint.x) *
        GetBands(height, windows.From.y, windows.To.y, windows.Cell.y, footprint.y) * isInside;

    // In the distance, the average replaces single windows that would flicker.
    uint3 key = uint3(uint(cell.x) + (input.Seed & 0xFF), uint(max(cell.y, 0)) + (input.Seed >> 8 & 0xFF), 5);
    float random = GetRandom(key, 4096);
    float isLit = random < windows.LitShare;
    float distance = saturate(max(footprint.x / cellWidth, footprint.y / windows.Cell.y) * 1.5 - 0.5);
    float brightness = lerp(isLit * (0.35 + 1.3 * frac(random * 97)), windows.LitShare, distance);

    color = lerp(color, glassColor, coverage);

    // Blinds hang down to different heights.
    float blindShare = frac(random * 31) * 0.9;
    float fromTop = (cell.y * windows.Cell.y + windows.To.y - height) / (windows.To.y - windows.From.y);
    float blinds = lerp(lerp(1, 0.45, GetBand(fromTop, 0, blindShare, footprint.y)), 0.8, distance);

    emission += windows.Light * (coverage * brightness * blinds);
}

// Shop windows, doors and gates.
void AddGroundFloor(VertexOutput input, float2 footprint, inout float3 color, inout float3 emission)
{
    static const float3 doorColor = float3(0.02, 0.014, 0.01);
    float2 place = input.Place;
    float seed = GetRandom(uint3(input.Seed & 0xFFF, 7, 1), 4096);

    if (input.Surface == TowerFacade || input.Surface == HotelFacade || input.Surface == ShopHouseFacade)
    {
        // Every shop is a few panes wide and has its own light.
        static const float shopWidth = 6;
        float shops = max(floor(input.Size.x / shopWidth), 1);
        float width = input.Size.x / shops;
        float random = GetRandom(uint3(uint(place.x / width) + (input.Seed & 0xFFF), 3, 9), 4096);
        float glass = GetBands(place.x, 0.3, width - 0.3, width, footprint.x) *
            GetBand(place.y, 0.4, 3.4, footprint.y) *
            (1 - GetBands(place.x, -0.04, 0.04, width / 3, footprint.x));
        float3 light = random < 0.3 ? float3(1, 0.7, 0.4) : random < 0.6 ? float3(0.7, 0.9, 1) : float3(1, 0.95, 0.85);

        color = lerp(color, 0.015, glass);
        emission += light * (glass * (random > 0.25 ? 0.9 * random : 0.02));
    }
    else if (input.Surface == HouseFacade)
    {
        // A door and a window beside it.
        float door = GetBand(place.x, 1, 2.1, footprint.x) * GetBand(place.y, 0, 2.3, footprint.y);
        float window = GetBand(place.x, 3.2, max(input.Size.x - 1.2, 3.3), footprint.x) *
            GetBand(place.y, 0.8, 2.4, footprint.y);
        color = lerp(color, doorColor, max(door, window));
        emission += float3(1, 0.6, 0.28) * (window * (seed < 0.4 ? 0.8 : 0.01));
    }
    else if (input.Surface == HallFacade)
    {
        // Rolling gates.
        float gates = GetBands(place.x, 2, 7, 10, footprint.x) * GetBand(place.y, 0, 4.5, footprint.y) *
            (place.x < floor(input.Size.x / 10) * 10);
        float slats = GetBands(place.y, 0, 0.05, 0.3, footprint.y);
        color = lerp(color, float3(0.12, 0.13, 0.14) * (1 - 0.5 * slats), gates);
    }
}

// How bright a tube between two points shines at a position. The glow around it fades slowly.
float GetTube(float2 position, float2 from, float2 to, float footprint)
{
    static const float radius = 0.045;

    float2 along = to - from;
    float share = saturate(dot(position - from, along) / dot(along, along));
    float distance = length(position - from - along * share);

    return 1 - smoothstep(radius, radius + max(footprint, 0.02), distance) + 0.12 * exp(-distance * 12);
}

// Tubes that form rings, diamonds or fans. They only decorate, so that no sign says anything by accident.
float GetOrnament(float2 position, uint kind, float softness)
{
    static const float radius = 0.03;

    // Two rings or two diamonds inside of each other.
    float round = length(position);
    float corner = abs(position.x) + abs(position.y);
    float distance = kind % 3 == 0
        ? min(abs(round - 0.3), abs(round - 0.12))
        : min(abs(corner - 0.36), abs(corner - 0.16)) * 0.71;

    if (kind % 3 == 2)
    {
        // Arcs above each other, like the scales of a fish.
        float reach = length(position + float2(0, 0.25));
        distance = min(abs(reach - 0.5), min(abs(reach - 0.32), abs(reach - 0.14)));
        distance = position.y < -0.25 || abs(position.x) > 0.36 ? 1 : distance;
    }

    return 1 - smoothstep(radius, radius + max(softness, 0.02), distance) + 0.12 * exp(-distance * 12);
}

// Neon tubes in the shape of letters that do not form words, inside of a frame.
float3 GetSignLight(VertexOutput input, float2 footprint)
{
    // The seven strokes of a digital clock, one bit for each: top, upper left, upper right, middle, lower left, lower
    // right, bottom. These look like A, C, E, F, H, J, L, O, P, S and U.
    static const uint letters[11] = { 63, 83, 91, 27, 62, 100, 82, 119, 31, 107, 118 };
    static const float2 strokes[7][2] =
    {
        { float2(0, 1), float2(1, 1) }, { float2(0, 0.5), float2(0, 1) }, { float2(1, 0.5), float2(1, 1) },
        { float2(0, 0.5), float2(1, 0.5) }, { float2(0, 0), float2(0, 0.5) }, { float2(1, 0), float2(1, 0.5) },
        { float2(0, 0), float2(1, 0) }
    };

    bool isUpright = input.Size.y > input.Size.x;
    float cellSize = min(input.Size.x, input.Size.y);
    float extent = max(input.Size.x, input.Size.y);
    float count = max(floor(extent / (cellSize * (isUpright ? 1 : 0.75))), 1);
    float cellLength = extent / count;
    float along = isUpright ? input.Size.y - input.Place.y : input.Place.x;
    float index = min(floor(along / cellLength), count - 1);

    // From the middle of the letter, in shares of its size.
    float2 cell = isUpright
        ? float2(input.Place.x - cellSize / 2, (index + 0.5) * cellLength - along)
        : float2(along - (index + 0.5) * cellLength, input.Place.y - cellSize / 2);
    float2 position = cell / cellSize / float2(0.42, 0.6) + 0.5;
    float softness = max(footprint.x, footprint.y) / cellSize * 1.5;

    uint letter = letters[uint(GetRandom(uint3(uint(index), input.Seed & 0xFFF, 21), 4096) * 10.99)];
    float brightness = input.Surface == OrnamentSign ? GetOrnament(cell / cellSize, letter, softness) : 0;

    for (uint i = 0; i < 7 && input.Surface == Sign; i++)
    {
        if ((letter >> i & 1) != 0)
        {
            brightness = max(brightness, GetTube(position, strokes[i][0], strokes[i][1], softness));
        }
    }

    float2 toEdge = min(input.Place, input.Size - input.Place) / cellSize;
    float edge = abs(min(toEdge.x, toEdge.y) - 0.07);
    brightness = max(brightness, 0.7 * (1 - smoothstep(0.015, 0.015 + max(softness, 0.01), edge)));

    // In the distance, the average replaces the tubes. The middle of a tube is nearly white.
    brightness = lerp(brightness, 0.22, saturate(softness * 4 - 0.5));

    return (input.Color * 5 + 0.6 * brightness) * brightness;
}

float3 GetPlainColor(VertexOutput input, float2 footprint)
{
    float3 color = input.Color;

    // Dirt runs down from the top and rises from the ground.
    float dirt = GetNoise(float3(input.Place.x * 0.7 + (input.Seed & 0xFF), max(input.Place.y, 0) * 0.12, 0.5), 1024);
    color *= 0.75 + 0.35 * dirt;
    color *= lerp(0.7, 1, saturate(input.Place.y / 1.5));

    if (input.Surface == HallFacade || input.Surface == Container)
    {
        color *= 1 - 0.35 * GetBands(input.Place.x, 0, 0.12, 0.28, footprint.x);
    }

    if (input.Surface == Container)
    {
        // The edges between stacked containers and their doors.
        static const float containerHeight = 2.6;
        color *= 1 - 0.7 * GetBands(input.Place.y, -0.05, 0.05, containerHeight, footprint.y);
    }

    if (input.Surface == Lattice)
    {
        // Dark gaps between two edges and crossing struts.
        float2 cell = float2(input.Place.x / input.Size.x, frac(input.Place.y / input.Size.x));
        float strut = min(abs(cell.x - cell.y), abs(cell.x + cell.y - 1));
        float edge = min(cell.x, 1 - cell.x);
        float softness = max(footprint.x, footprint.y) / input.Size.x + 0.01;
        float metal = max(1 - smoothstep(0.07, 0.07 + softness, strut), 1 - smoothstep(0.1, 0.1 + softness, edge));
        color *= lerp(0.06, 1, metal);
    }

    if (input.Surface == Tiles)
    {
        color *= 1 - 0.45 * GetBands(input.Place.y, 0, 0.08, 0.34, footprint.y);
        color *= 1 - 0.25 * GetBands(input.Place.x, 0, 0.05, 0.24, footprint.x);
    }

    if (input.Surface == CollegeFacade)
    {
        // Bricks with bright joints, above a base of stone and between frames of stone.
        static const float3 stone = float3(0.4, 0.37, 0.32);
        float row = floor(input.Place.y / 0.09);
        float shift = frac(row / 2) * 0.27;
        float joints = max(
            GetBands(input.Place.y, 0, 0.012, 0.09, footprint.y),
            GetBands(input.Place.x + shift, 0, 0.012, 0.27, footprint.x));
        color *= 1 + 0.5 * joints;

        float columns = max(floor(input.Size.x / 3.2), 1);
        float cellWidth = input.Size.x / columns;
        float stretch = cellWidth / 3.2;
        bool isFloor = (floor(input.Place.y / 4.2) + 1) * 4.2 <= input.Size.y + 0.3;
        float frames = GetBands(input.Place.x, 0.9 * stretch - 0.16, 2.3 * stretch + 0.16, cellWidth, footprint.x) *
            GetBands(input.Place.y, 0.8, 3.75, 4.2, footprint.y) * isFloor;
        float ledges = GetBands(input.Place.y, -0.12, 0.12, 4.2, footprint.y);
        color = lerp(color, stone * color.g * 9, max(max(frames, ledges), input.Place.y < 0.8));
    }

    if (input.Surface == HouseFacade || input.Surface == HotelFacade)
    {
        // A ledge between the floors.
        float floorHeight = input.Surface == HouseFacade ? 3.1 : 3.3;
        float groundFloor = input.Surface == HouseFacade ? 3.4 : 4.5;
        float ledge = GetBands(input.Place.y - groundFloor, -0.08, 0.08, floorHeight, footprint.y);
        color *= 1 + 0.25 * ledge;
    }

    return color;
}

float4 FragmentMain(VertexOutput input) : SV_Target
{
    ViewConstants view = ViewBuffers[constants.ViewBuffer][constants.ViewIndex];
    float2 footprint = max(fwidth(input.Place), 1e-4);
    float3 color = GetPlainColor(input, footprint);
    float3 emission = 0;
    bool hasWindows = (input.Surface >= TowerFacade && input.Surface <= HallFacade) ||
        input.Surface == VillaFacade || input.Surface == ShopHouseFacade || input.Surface == CollegeFacade;

    if (input.Surface == Glow)
    {
        // Nearly white in the middle, like the tubes of a sign.
        return float4(ApplyFog(view, input.Color * 4 + 0.5, input.CameraOffset, input.Position.xy), 1);
    }

    if (input.Surface == Paper)
    {
        return float4(ApplyFog(view, input.Color * 2.5, input.CameraOffset, input.Position.xy), 1);
    }

    if (input.Surface == Sign || input.Surface == OrnamentSign)
    {
        return float4(ApplyFog(
            view, GetSignLight(input, footprint), input.CameraOffset, input.Position.xy), 1);
    }

    if (hasWindows)
    {
        AddWindows(GetWindows(input.Surface, input.Seed), input, footprint, color, emission);
        AddGroundFloor(input, footprint, color, emission);
    }

    color = ShadeSurface(view, color, normalize(input.Normal), input.CameraOffset) + emission;
    return float4(ApplyFog(view, color, input.CameraOffset, input.Position.xy), 1);
}
