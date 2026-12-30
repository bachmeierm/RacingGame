namespace RacingGame.Audio;

/// <summary>
/// The sounds of the menu in the workshop: the camera rushes past and locks in, a part is screwed on, or refused.
/// </summary>
/// <remarks>The members may be used by another thread than the one that renders.</remarks>
public sealed class WorkshopSynthesizer : ISynthesizer
{
    // All times in seconds, all frequencies in Hz.
    private const float SampleTime = 1f / AudioDevice.SampleRate;

    // The rush of air gets brighter in the middle of the way.
    private const float RushTime = 0.36f;
    private const float RushLowest = 260f;
    private const float RushFrequency = 500f;
    private const float RushFrequencyRise = 2400f;
    private const float RushStrength = 1.5f;

    // When the camera arrives. It is still moving a little then.
    private const float LatchTime = 0.27f;
    private const float LatchStrength = 0.55f;

    private const float AirDecay = 0.045f;
    private const float AirPause = 0.11f;
    private const float AirStrength = 0.4f;
    private const float AirLowest = 2200f;

    private const float HissDecay = 0.13f;
    private const float HissStrength = 0.9f;
    private const float HissFrequency = 6500f;
    private const float HissFlutter = 24f;

    // An impact wrench, followed by the part that falls into place.
    private const float WrenchTime = 0.42f;
    private const float WrenchBlows = 23f;
    private const float WrenchStrength = 0.24f;
    private const float WrenchNoise = 0.12f;
    private const float FinalBlowTime = 0.5f;
    private const float FinalBlowStrength = 1.1f;
    private const float BassStrength = 0.8f;
    private const float BuyingTime = 1.6f;

    private const float RefusalTime = 0.24f;
    private const float RefusalFrequency = 110f;
    private const float RefusalStrength = 0.3f;

    // Steel swings at many frequencies that do not fit together. Frequency, decay, strength.
    private static readonly (float Frequency, float Decay, float Strength)[] Modes =
    [
        (172f, 0.05f, 0.9f),
        (653f, 0.07f, 0.5f),
        (1490f, 0.09f, 0.4f),
        (2670f, 0.08f, 0.28f),
        (4180f, 0.06f, 0.2f)
    ];

    private readonly Trigger move = new();
    private readonly Trigger buy = new();
    private readonly Trigger refuse = new();
    private readonly Resonator[] resonators = new Resonator[Modes.Length];
    private volatile LatchSound nextLatch;
    private Resonator bass;
    private Noise noise = new(0x51ED270B);
    private LowPass rushHigh;
    private LowPass rushLow;
    private LowPass airLow;
    private LowPass hiss;
    private LatchSound latch;

    // Long over.
    private float moveTime = 10f;
    private float buyTime = float.PositiveInfinity;
    private float refusalTime = float.PositiveInfinity;
    private float air;
    private float hissing;

    public WorkshopSynthesizer()
    {
        for (var i = 0; i < Modes.Length; i++)
        {
            resonators[i].Tune(Modes[i].Frequency, Modes[i].Decay);
        }

        bass.Tune(frequency: 54f, decayTime: 0.2f);
    }

    /// <summary>The camera starts to move. A movement that has not arrived yet is not heard any longer.</summary>
    /// <param name="arrival">What is heard at the end.</param>
    public void Move(LatchSound arrival)
    {
        nextLatch = arrival;
        move.Pull(1f);
    }

    /// <summary>A part is mounted.</summary>
    public void Buy() => buy.Pull(1f);

    /// <summary>The part cannot be bought.</summary>
    public void Refuse() => refuse.Pull(1f);

    public void Render(Span<float> samples)
    {
        if (move.Take() > 0f)
        {
            latch = nextLatch;
            moveTime = 0f;
        }

        if (buy.Take() > 0f)
        {
            buyTime = 0f;
        }

        if (refuse.Take() > 0f)
        {
            refusalTime = 0f;
        }

        // They change slowly enough to calculate them only once for each buffer.
        var rush = GetRush();
        var rushAmount = LowPass.GetAmount(RushFrequency + RushFrequencyRise * rush);
        var rushLowAmount = LowPass.GetAmount(RushLowest);
        var airAmount = LowPass.GetAmount(AirLowest);
        var hissAmount = LowPass.GetAmount(HissFrequency * MathF.Max(MathF.Min(hissing, 1f), 0.15f));
        var airDecay = MathF.Exp(-SampleTime / AirDecay);
        var hissDecay = MathF.Exp(-SampleTime / HissDecay);

        foreach (ref var sample in samples)
        {
            var white = noise.Next();
            var blow = AdvanceLatch() + AdvancePurchase(white, out var burr);
            var sum = burr + GetRefusal();

            for (var i = 0; i < resonators.Length; i++)
            {
                sum += resonators[i].Advance(blow * Modes[i].Strength);
            }

            var wind = rushHigh.Filter(white, rushAmount);
            sum += (wind - rushLow.Filter(wind, rushLowAmount)) * GetRush() * RushStrength;
            sum += (white - airLow.Filter(white, airAmount)) * air * AirStrength;

            var flutter = 0.7f + 0.3f * MathF.Sin(moveTime * MathF.Tau * HissFlutter);
            sum += hiss.Filter(white, hissAmount) * hissing * flutter * HissStrength;

            sample = MathF.Tanh(sum);
            air *= airDecay;
            hissing *= hissDecay;
        }
    }

    /// <returns>True for the one step in which the time passes the moment.</returns>
    private static bool Passes(float before, float after, float moment) => before < moment && after >= moment;

    private float GetRush()
    {
        var share = moveTime / RushTime;
        return share < 1f ? MathF.Sin(share * MathF.PI) : 0f;
    }

    /// <returns>The blow against the steel.</returns>
    private float AdvanceLatch()
    {
        var before = moveTime;
        moveTime += SampleTime;

        if (Passes(before, moveTime, LatchTime))
        {
            air = latch == LatchSound.Air ? 1f : air;
            hissing = latch == LatchSound.Hiss ? 1f : hissing;

            // The others click quietly.
            return latch == LatchSound.Metal ? LatchStrength : LatchStrength * 0.25f;
        }

        if (latch == LatchSound.Air && Passes(before, moveTime, LatchTime + AirPause))
        {
            air = 0.7f;
        }

        return 0f;
    }

    /// <param name="white">Noise.</param>
    /// <param name="sound">What is heard directly.</param>
    /// <returns>The blow against the steel.</returns>
    private float AdvancePurchase(float white, out float sound)
    {
        if (buyTime > BuyingTime)
        {
            sound = 0f;
            return 0f;
        }

        var before = buyTime;
        buyTime += SampleTime;
        var isFinalBlow = Passes(before, buyTime, FinalBlowTime);
        sound = bass.Advance(isFinalBlow ? BassStrength : 0f);

        if (buyTime < WrenchTime)
        {
            var progress = buyTime * WrenchBlows % 1f;
            sound += white * WrenchNoise * (1f - progress);
            return (int)(buyTime * WrenchBlows) != (int)(before * WrenchBlows) ? WrenchStrength : 0f;
        }

        return isFinalBlow ? FinalBlowStrength : 0f;
    }

    /// <summary>Two short, low tones.</summary>
    private float GetRefusal()
    {
        if (refusalTime >= RefusalTime)
        {
            return 0f;
        }

        refusalTime += SampleTime;
        var progress = refusalTime / RefusalTime * 2f % 1f;
        var envelope = Math.Clamp(MathF.Min(progress, 0.75f - progress) * 20f, 0f, 1f);

        return MathF.Tanh(MathF.Sin(refusalTime * MathF.Tau * RefusalFrequency) * 3f) * envelope * RefusalStrength;
    }
}
