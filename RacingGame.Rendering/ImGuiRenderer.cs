using System.Numerics;
using ImGuiNET;
using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>Draws the output of Dear ImGui. Uses pointers, because ImGui keeps its data in native memory.</summary>
internal sealed unsafe class ImGuiRenderer : IDisposable
{
    private readonly GraphicsDevice device;
    private readonly PipelineHandle pipeline;
    private readonly TextureHandle fontTexture;
    private readonly SamplerHandle sampler;

    public ImGuiRenderer(GraphicsDevice device, PixelFormat colorFormat, ImFontAtlasPtr fonts)
    {
        this.device = device;

        pipeline = ShaderLibrary.CreateGraphicsPipeline(
            device,
            "ImGui",
            new GraphicsPipelineDescription
            {
                ColorFormat = colorFormat,
                UsesAlphaBlending = true,
                IsDoubleSided = true
            });

        fonts.GetTexDataAsRGBA32(out byte* pixels, out var width, out var height, out var bytesPerPixel);

        fontTexture = device.CreateTexture(
            new TextureDescription((uint)width, (uint)height, PixelFormat.Rgba8Srgb),
            new ReadOnlySpan<byte>(pixels, width * height * bytesPerPixel),
            "ImGui font");

        fonts.SetTexID((nint)fontTexture.Index);

        sampler = device.CreateSampler(
            new SamplerDescription(TextureFilter.Linear, TextureAddressMode.ClampToEdge), "Linear clamp");
    }

    /// <returns>False if the pointer is null or there is nothing to draw.</returns>
    public static bool HasContent(ImDrawDataPtr drawData) =>
        drawData.NativePtr != null && drawData.TotalVtxCount > 0;

    /// <param name="commands">Records the draws.</param>
    /// <param name="drawData">Must have content.</param>
    public void Draw(CommandList commands, ImDrawDataPtr drawData)
    {
        var vertices = device.AllocateFrameData<ImDrawVert>(drawData.TotalVtxCount);
        var indices = device.AllocateFrameData<ushort>(drawData.TotalIdxCount);
        var vertexOffset = 0;
        var indexOffset = 0;

        // Maps pixels to clip space, where Y points up.
        var scale = new Vector2(2f, -2f) / drawData.DisplaySize;
        var offset = new Vector2(-1f, 1f) - drawData.DisplayPos * scale;

        commands.BindPipeline(pipeline);
        commands.BindIndexBuffer(indices.Buffer);

        for (var i = 0; i < drawData.CmdListsCount; i++)
        {
            var list = drawData.CmdLists[i];
            var listVertices = new ReadOnlySpan<ImDrawVert>((void*)list.VtxBuffer.Data, list.VtxBuffer.Size);
            var listIndices = new ReadOnlySpan<ushort>((void*)list.IdxBuffer.Data, list.IdxBuffer.Size);

            listVertices.CopyTo(vertices.Elements[vertexOffset..]);
            listIndices.CopyTo(indices.Elements[indexOffset..]);

            for (var j = 0; j < list.CmdBuffer.Size; j++)
            {
                var command = list.CmdBuffer[j];

                if (!TrySetScissor(commands, drawData, command.ClipRect))
                {
                    continue;
                }

                commands.SetConstants(new Constants(
                    scale,
                    offset,
                    vertices.Buffer.Index,
                    vertices.FirstElement,
                    (uint)command.GetTexID(),
                    sampler.Index));

                commands.DrawIndexed(
                    command.ElemCount,
                    firstIndex: indices.FirstElement + (uint)indexOffset + command.IdxOffset,
                    vertexOffset: vertexOffset + (int)command.VtxOffset);
            }

            vertexOffset += listVertices.Length;
            indexOffset += listIndices.Length;
        }
    }

    public void Dispose()
    {
        device.Destroy(sampler);
        device.Destroy(fontTexture);
        device.Destroy(pipeline);
    }

    /// <returns>False if the rectangle is empty or outside of the window.</returns>
    private static bool TrySetScissor(CommandList commands, ImDrawDataPtr drawData, Vector4 clipRect)
    {
        var origin = drawData.DisplayPos;
        var min = Vector2.Max(new Vector2(clipRect.X, clipRect.Y) - origin, Vector2.Zero);
        var max = Vector2.Min(new Vector2(clipRect.Z, clipRect.W) - origin, drawData.DisplaySize);

        if (max.X <= min.X || max.Y <= min.Y)
        {
            return false;
        }

        commands.SetScissor((int)min.X, (int)min.Y, (uint)(max.X - min.X), (uint)(max.Y - min.Y));
        return true;
    }

    /// <remarks>Must match ImGui.hlsl.</remarks>
    private readonly record struct Constants(
        Vector2 Scale,
        Vector2 Offset,
        uint VertexBuffer,
        uint FirstVertex,
        uint Texture,
        uint Sampler);
}
