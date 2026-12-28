#pragma once

struct FullscreenOutput
{
    float4 Position : SV_Position;
    float2 TextureCoordinate : TEXCOORD;
};

// One triangle that is larger than the screen, so that there is no edge across the picture.
FullscreenOutput VertexMain(uint vertexId : SV_VertexID)
{
    float2 corner = float2((vertexId << 1) & 2, vertexId & 2);

    FullscreenOutput output;
    output.Position = float4(corner * 2 - 1, 0, 1);
    output.TextureCoordinate = float2(corner.x, 1 - corner.y);

    return output;
}
