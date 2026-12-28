using System.Diagnostics;
using System.Numerics;
using NUnit.Framework;
using RacingGame.Rendering;
using RacingGame.RHI;

namespace RacingGame.Tests.RHI;

/// <summary>Checks the CPU budget from docs/RHI.md. Run explicitly in a Release build.</summary>
[Explicit]
public sealed class DrawPerformanceTests : DeviceFixture
{
    protected override bool UseValidation => false;

    [Test]
    public void RecordingTenThousandDrawsStaysInBudget()
    {
        const int warmUpFrames = 200;
        const int measuredFrames = 200;
        const int drawCount = 10_000;
        const int drawsPerPipeline = 100;

        var pipeline = ShaderLibrary.CreateGraphicsPipeline(
            Device, "ImGui", new GraphicsPipelineDescription { ColorFormat = Swapchain.Format });
        // All vertices are at the same position, so that only the CPU cost counts.
        var vertices = Device.CreateBuffer<float>(new float[15], "Degenerate triangle");
        var constants = new Constants(Vector2.One, Vector2.Zero, vertices.Index, FirstVertex: 0, Texture: 0, Sampler: 0);
        var durations = new double[measuredFrames];

        for (var i = -warmUpFrames; i < measuredFrames; i++)
        {
            var commands = BeginFrame(out var backBuffer);
            var start = Stopwatch.GetTimestamp();

            for (var draw = 0; draw < drawCount; draw++)
            {
                if (draw % drawsPerPipeline == 0)
                {
                    commands.BindPipeline(pipeline);
                }

                commands.SetConstants(constants);
                commands.Draw(vertexCount: 3);
            }

            if (i >= 0)
            {
                durations[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            }

            EndFrame(commands, backBuffer);
        }

        Device.Destroy(vertices);
        Device.Destroy(pipeline);
        Array.Sort(durations);

        var median = durations[measuredFrames / 2];
        TestContext.Out.WriteLine($"Median {median:F2} ms, 99th percentile {durations[measuredFrames * 99 / 100]:F2} ms");

        Assert.That(median, Is.LessThan(2.0));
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
