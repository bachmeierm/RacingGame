using System.Numerics;
using NUnit.Framework;
using RacingGame.RHI;

namespace RacingGame.Tests.RHI;

public sealed class VulkanDeviceTests : DeviceFixture
{
    private const int Megabyte = 1024 * 1024;

    [Test]
    public void StreamingResourcesDoesNotAllocate()
    {
        const int warmUpFrames = 10;
        const int measuredFrames = 100;

        var vertices = new float[256];
        var pixels = new byte[64 * 64 * 4];
        var buffer = Device.CreateBuffer<float>(vertices, "Streamed buffer");
        var texture = CreateTexture(pixels);

        StreamResources(warmUpFrames);

        var before = GC.GetAllocatedBytesForCurrentThread();
        StreamResources(measuredFrames);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Device.Destroy(buffer);
        Device.Destroy(texture);

        Assert.That(allocated, Is.Zero);

        void StreamResources(int frameCount)
        {
            for (var i = 0; i < frameCount; i++)
            {
                var commands = BeginFrame(out var backBuffer);

                Device.Destroy(buffer);
                Device.Destroy(texture);
                buffer = Device.CreateBuffer<float>(vertices, "Streamed buffer");
                texture = CreateTexture(pixels);

                EndFrame(commands, backBuffer);
            }
        }

        TextureHandle CreateTexture(byte[] data) => Device.CreateTexture(
            new TextureDescription(Width: 64, Height: 64, PixelFormat.Rgba8Srgb), data, "Streamed texture");
    }

    [Test]
    public void UploadsMayExceedTheStagingMemoryInTotal()
    {
        var data = new byte[30 * Megabyte];
        var buffers = new BufferHandle[5];

        for (var i = 0; i < buffers.Length; i++)
        {
            buffers[i] = Device.CreateBuffer<byte>(data, $"Large buffer {i}");
        }

        var commands = BeginFrame(out var backBuffer);
        EndFrame(commands, backBuffer);

        foreach (var buffer in buffers)
        {
            Device.Destroy(buffer);
        }
    }

    [Test]
    public void DestroyedHandlesAreRejected()
    {
        var buffer = Device.CreateBuffer<int>([1, 2, 3], "Buffer");
        Device.Destroy(buffer);

        Assert.That(() => Device.Destroy(buffer), Throws.InvalidOperationException);
    }

    [Test]
    public void ResourcesOfTheDeviceCannotBeDestroyed()
    {
        var commands = BeginFrame(out var backBuffer);
        var frameDataBuffer = Device.AllocateFrameData<int>(1).Buffer;

        Assert.That(() => Device.Destroy(backBuffer), Throws.InvalidOperationException);
        Assert.That(() => Device.Destroy(frameDataBuffer), Throws.InvalidOperationException);

        EndFrame(commands, backBuffer);
    }

    [Test]
    public void FrameDataIsIndexedInWholeElements()
    {
        var commands = BeginFrame(out var backBuffer);

        Device.AllocateFrameData<byte>(5);
        var first = Device.AllocateFrameData<Vector3>(2);
        var second = Device.AllocateFrameData<Vector3>(1);

        Assert.That(first.FirstElement, Is.EqualTo(1));
        Assert.That(second.FirstElement, Is.EqualTo(3));

        EndFrame(commands, backBuffer);
    }

    [Test]
    public void FrameDataIsLimited()
    {
        Assert.That(() => Device.AllocateFrameData<int>(1), Throws.InvalidOperationException, "No frame has begun.");

        var commands = BeginFrame(out var backBuffer);

        Assert.That(() => Device.AllocateFrameData<byte>(17 * Megabyte), Throws.InvalidOperationException);

        EndFrame(commands, backBuffer);
    }

#if DEBUG
    [Test]
    public void TypesWithoutFixedFieldOrderAreRejected()
    {
        Assert.That(() => Device.CreateBuffer<(float, Vector2)>([default], "Tuple"), Throws.ArgumentException);
    }
#endif

    [Test]
    public void FramesCannotOverlap()
    {
        var commands = BeginFrame(out var backBuffer);

        Assert.That(() => Swapchain.Resize(640, 360), Throws.InvalidOperationException);
        Assert.That(() => Device.TryBeginFrame(Swapchain, out _), Throws.InvalidOperationException);

        EndFrame(commands, backBuffer);
    }
}
