using System.Numerics;
using NUnit.Framework;
using RacingGame.Audio;

namespace RacingGame.Tests.Audio;

public sealed class AudioDeviceTests
{
    [Test]
    public void VoicesAreRefilledWithoutAllocatingUntilTheDeviceCloses()
    {
        using var device = AudioDevice.TryOpen();

        if (device == null)
        {
            Assert.Ignore("This computer has no audio output.");
        }

        // Tests must not make noise.
        device.Volume = 0f;
        var counter = new Counter();
        var voice = device.AddVoice(counter, fullVolumeDistance: 5f);
        voice.Place(Vector3.UnitX, Vector3.Zero, volume: 1f, pitch: 1f);
        Thread.Sleep(300);
        var (startSamples, startBytes) = (counter.SampleCount, counter.AllocatedBytes);
        var before = Allocations.StartMeasuring();

        for (var i = 0; i < 50; i++)
        {
            voice.Place(new Vector3(i, 0f, 0f), Vector3.UnitX, volume: 0.5f, pitch: 0.9f);
            Thread.Sleep(10);
        }

        Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
        Assert.That(counter.SampleCount - startSamples, Is.InRange(
            AudioDevice.SampleRate / 5, AudioDevice.SampleRate * 3));
        Assert.That(counter.AllocatedBytes, Is.EqualTo(startBytes));
    }

    private sealed class Counter : ISynthesizer
    {
        private volatile int sampleCount;
        private long allocatedBytes;

        public int SampleCount => sampleCount;

        /// <summary>What the calling thread has allocated in total.</summary>
        public long AllocatedBytes => Interlocked.Read(ref allocatedBytes);

        public void Render(Span<float> samples)
        {
            samples.Clear();
            sampleCount += samples.Length;
            Interlocked.Exchange(ref allocatedBytes, GC.GetAllocatedBytesForCurrentThread());
        }
    }
}
