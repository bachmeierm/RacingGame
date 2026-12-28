#pragma once

// All resources live in one descriptor set. The array index is the index of the resource handle.
// The bindings must match BindlessDescriptors.cs. A storage buffer is declared by the shader that knows its type:
//
//     [[vk::binding(BufferBinding, 0)]] StructuredBuffer<Vertex> VertexBuffers[];

static const uint BufferBinding = 2;

[[vk::binding(0, 0)]] Texture2D<float4> Textures[];
[[vk::binding(1, 0)]] SamplerState Samplers[];
[[vk::binding(1, 0)]] SamplerComparisonState ComparisonSamplers[];
