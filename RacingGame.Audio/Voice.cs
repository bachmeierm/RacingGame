using System.Numerics;
using Silk.NET.OpenAL;

namespace RacingGame.Audio;

/// <summary>A sound at a place that plays until the device is closed.</summary>
public sealed unsafe class Voice
{
    // 43 ms in total. Less would react faster to the pedals, but break off when the computer is busy.
    private const int BufferCount = 4;
    private const int SamplesPerBuffer = 512;

    private readonly AL api;
    private readonly ISynthesizer synthesizer;
    private readonly uint source;
    private readonly float[] samples = new float[SamplesPerBuffer];
    private readonly short[] encodedSamples = new short[SamplesPerBuffer];

    internal Voice(AL api, ISynthesizer synthesizer, float fullVolumeDistance)
    {
        this.api = api;
        this.synthesizer = synthesizer;
        source = api.GenSource();
        api.SetSourceProperty(source, SourceFloat.Gain, 0f);
        api.SetSourceProperty(source, SourceFloat.ReferenceDistance, fullVolumeDistance);

        for (var i = 0; i < BufferCount; i++)
        {
            Enqueue(api.GenBuffer());
        }

        api.SourcePlay(source);
    }

    /// <param name="position">The place relative to the camera, in the directions of the camera.</param>
    /// <param name="velocity">The velocity relative to the camera in m/s, which shifts the pitch.</param>
    /// <param name="volume">The loudness nearby, where 1 changes nothing.</param>
    /// <param name="pitch">The factor for the speed at which the sound plays. Must be positive.</param>
    public void Place(Vector3 position, Vector3 velocity, float volume, float pitch)
    {
        api.SetSourceProperty(source, SourceVector3.Position, position.X, position.Y, position.Z);
        api.SetSourceProperty(source, SourceVector3.Velocity, velocity.X, velocity.Y, velocity.Z);
        api.SetSourceProperty(source, SourceFloat.Gain, volume);
        api.SetSourceProperty(source, SourceFloat.Pitch, pitch);
    }

    public void Mute() => api.SetSourceProperty(source, SourceFloat.Gain, 0f);

    /// <summary>Calculates the next part of the sound. Only the audio thread may call this.</summary>
    internal void Refill()
    {
        api.GetSourceProperty(source, GetSourceInteger.BuffersProcessed, out var playedBuffers);

        for (; playedBuffers > 0; playedBuffers--)
        {
            uint buffer;
            api.SourceUnqueueBuffers(source, 1, &buffer);
            Enqueue(buffer);
        }

        // A source stops when all of its buffers were played before the thread came back.
        api.GetSourceProperty(source, GetSourceInteger.SourceState, out var state);

        if (state != (int)SourceState.Playing)
        {
            api.SourcePlay(source);
        }
    }

    internal void Destroy()
    {
        api.SourceStop(source);
        var buffers = stackalloc uint[BufferCount];
        api.SourceUnqueueBuffers(source, BufferCount, buffers);
        api.DeleteSource(source);
        api.DeleteBuffers(BufferCount, buffers);
    }

    private void Enqueue(uint buffer)
    {
        synthesizer.Render(samples);

        for (var i = 0; i < samples.Length; i++)
        {
            encodedSamples[i] = (short)(Math.Clamp(samples[i], -1f, 1f) * short.MaxValue);
        }

        fixed (short* data = encodedSamples)
        {
            api.BufferData(
                buffer, BufferFormat.Mono16, data, encodedSamples.Length * sizeof(short), AudioDevice.SampleRate);
        }

        api.SourceQueueBuffers(source, 1, &buffer);
    }
}
