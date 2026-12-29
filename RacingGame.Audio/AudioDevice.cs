using Silk.NET.OpenAL;

namespace RacingGame.Audio;

/// <summary>
/// Plays calculated sounds on the default output. The listener stays at the origin, looks along -Z and has Y above
/// itself, so all positions are relative to the camera.
/// </summary>
/// <remarks>
/// A thread of its own refills the voices, because a long frame would interrupt the sound otherwise. The functions of
/// OpenAL Soft can be called by several threads at the same time.
/// </remarks>
public sealed unsafe class AudioDevice : IDisposable
{
    public const int SampleRate = 48_000;

    // Shorter than the time that is buffered. Windows may wake the thread up to 16 ms later.
    private static readonly TimeSpan RefillInterval = TimeSpan.FromMilliseconds(4);

    private readonly ALContext contextApi;
    private readonly AL api;
    private readonly Device* device;
    private readonly Context* context;
    private readonly Thread thread;

    // Replaced as a whole, so that the thread never sees a half finished list.
    private volatile Voice[] voices = [];
    private volatile bool isClosing;

    private AudioDevice(ALContext contextApi, Device* device, Context* context)
    {
        this.contextApi = contextApi;
        this.device = device;
        this.context = context;
        api = AL.GetApi(soft: true);
        api.DistanceModel(DistanceModel.InverseDistanceClamped);
        thread = new Thread(RefillVoices)
        {
            Name = "Audio",
            IsBackground = true,
            Priority = ThreadPriority.AboveNormal
        };
        thread.Start();
    }

    /// <summary>The loudness of everything, where 1 changes nothing.</summary>
    public float Volume
    {
        set => api.SetListenerProperty(ListenerFloat.Gain, value);
    }

    /// <returns>Null if the computer has no working output. The game stays silent then.</returns>
    public static AudioDevice? TryOpen()
    {
        var contextApi = ALContext.GetApi(soft: true);
        var device = contextApi.OpenDevice("");

        if (device == null)
        {
            contextApi.Dispose();
            return null;
        }

        var context = contextApi.CreateContext(device, null);

        if (context == null || !contextApi.MakeContextCurrent(context))
        {
            if (context != null)
            {
                contextApi.DestroyContext(context);
            }

            contextApi.CloseDevice(device);
            contextApi.Dispose();
            return null;
        }

        return new AudioDevice(contextApi, device, context);
    }

    /// <summary>Starts to play a sound, which is silent until it is placed. Only call this while loading.</summary>
    /// <param name="synthesizer">Belongs to the audio thread from now on.</param>
    /// <param name="fullVolumeDistance">
    /// Up to this distance in meters it is as loud as possible. Each doubling halves it.
    /// </param>
    public Voice AddVoice(ISynthesizer synthesizer, float fullVolumeDistance)
    {
        var voice = new Voice(api, synthesizer, fullVolumeDistance);
        voices = [.. voices, voice];

        return voice;
    }

    public void Dispose()
    {
        isClosing = true;
        thread.Join();

        foreach (var voice in voices)
        {
            voice.Destroy();
        }

        contextApi.MakeContextCurrent(null);
        contextApi.DestroyContext(context);
        contextApi.CloseDevice(device);
        api.Dispose();
        contextApi.Dispose();
    }

    private void RefillVoices()
    {
        while (!isClosing)
        {
            foreach (var voice in voices)
            {
                voice.Refill();
            }

            Thread.Sleep(RefillInterval);
        }
    }
}
