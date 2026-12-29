namespace RacingGame.Audio;

/// <summary>
/// Calculates a V8 from its single combustions. Each one sends a pressure pulse into the exhaust pipe of its row of
/// cylinders. The open end reflects the pulses, so the pipe resonates.
/// </summary>
/// <remarks>The properties may be set by another thread than the one that renders.</remarks>
public sealed class EngineSynthesizer : ISynthesizer
{
    private const int RowCount = 2;
    private const int CombustionsPerTurn = 4;

    // The other row has slightly longer pipes, so that both do not resonate at the same frequency.
    private const float SecondPipeFactor = 1.13f;
    private const float MaxExhaustLength = 6f;
    // In hot exhaust gas in m/s.
    private const float ExhaustGasSpeedOfSound = 500f;

    // How much of a pulse the open end of a pipe sends back, and how dull the way back makes it.
    private const float Reflection = 0.62f;
    private const float ReflectionBrightness = 0.65f;

    // A pulse lasts as long as the crankshaft needs for this angle in radians, but not longer than the time in seconds.
    private const float PulseAngle = 0.3f;
    private const float MaxPulseDuration = 0.0025f;

    // Without throttle, the engine only pumps air.
    private const float CoastingStrength = 0.22f;

    // How quickly the sound follows the engine in 1/s. Steps between the frames would be audible.
    private const float FollowRate = 60f;

    // Removes the constant pressure, which no speaker can play.
    private const float LowestFrequency = 28f;
    private const float Overdrive = 3f;

    // Removing the constant pressure can double the largest value.
    private const float Headroom = 0.5f;

    private const float SampleDuration = 1f / AudioDevice.SampleRate;

    // The firing order of a V8 is regular, but not that of each row. This alternation makes its typical beat.
    private static readonly int[] RowOfCombustion = [0, 1, 1, 0, 1, 0, 0, 1];

    private readonly Pipe[] pipes = new Pipe[RowCount];
    private readonly float[] cylinderStrengths = new float[RowOfCombustion.Length];
    private readonly Random random = new(8);

    private volatile EngineTone tone;
    private volatile float targetSpeed;
    private volatile float targetLoad;

    private float speed;
    private float load;
    private float combustionProgress;
    private int nextCombustion;
    private float lowPass1;
    private float lowPass2;
    private float slowPressure;

    /// <param name="tone">How the engine sounds.</param>
    /// <param name="speed">The initial speed in rad/s.</param>
    public EngineSynthesizer(EngineTone tone, float speed)
    {
        this.tone = tone;
        targetSpeed = speed;
        this.speed = speed;
        var longestDelay = 2f * MaxExhaustLength * SecondPipeFactor / ExhaustGasSpeedOfSound;
        var longestPipe = (int)(longestDelay * AudioDevice.SampleRate) + 2;

        for (var i = 0; i < RowCount; i++)
        {
            pipes[i] = new Pipe(longestPipe);
        }

        for (var i = 0; i < cylinderStrengths.Length; i++)
        {
            // From -1 to 1, scaled by the unevenness.
            cylinderStrengths[i] = random.NextSingle() * 2f - 1f;
        }
    }

    public EngineTone Tone
    {
        set => tone = value;
    }

    /// <summary>The speed of the crankshaft in rad/s.</summary>
    public float Speed
    {
        set => targetSpeed = value;
    }

    /// <summary>How far the throttle is open, from 0 to 1.</summary>
    public float Load
    {
        set => targetLoad = value;
    }

    public void Render(Span<float> samples)
    {
        var current = tone;
        var length = MathF.Min(current.ExhaustLength, MaxExhaustLength);
        var delay = 2f * length / ExhaustGasSpeedOfSound * AudioDevice.SampleRate;
        pipes[0].Delay = (int)delay;
        pipes[1].Delay = (int)(delay * SecondPipeFactor);

        // They change slowly enough to calculate the costly functions only once for each buffer.
        var pulseDuration = MathF.Min(PulseAngle / MathF.Max(speed, 1f), MaxPulseDuration);
        var pulseDecay = MathF.Exp(-SampleDuration / pulseDuration);
        var pulseRise = 1f - MathF.Exp(-SampleDuration / (pulseDuration * 0.35f));
        var smoothing = GetLowPassAmount(
            current.CoastingCutoff * MathF.Pow(current.FullLoadCutoff / current.CoastingCutoff, load));
        var slowAmount = GetLowPassAmount(LowestFrequency);

        foreach (ref var sample in samples)
        {
            speed += (targetSpeed - speed) * FollowRate * SampleDuration;
            load += (targetLoad - load) * FollowRate * SampleDuration;
            combustionProgress += speed / MathF.Tau * CombustionsPerTurn * SampleDuration;

            if (combustionProgress >= 1f)
            {
                combustionProgress -= 1f;
                Ignite(current);
            }

            var pressure = 0f;

            for (var i = 0; i < RowCount; i++)
            {
                var noise = 1f + (random.NextSingle() * 2f - 1f) * current.Roughness * 2f;
                pressure += pipes[i].Advance(pulseDecay, pulseRise, noise) * (i == 0 ? 1f : 1f - current.Rumble);
            }

            lowPass1 += (pressure - lowPass1) * smoothing;
            lowPass2 += (lowPass1 - lowPass2) * smoothing;
            var distorted = MathF.Tanh(lowPass2 * Overdrive);
            slowPressure += (distorted - slowPressure) * slowAmount;
            sample = (distorted - slowPressure) * Headroom;
        }
    }

    /// <returns>The share of the difference that a filter follows with each sample.</returns>
    private static float GetLowPassAmount(float frequency) =>
        1f - MathF.Exp(-MathF.Tau * frequency * SampleDuration);

    private void Ignite(EngineTone current)
    {
        var strength = float.Lerp(CoastingStrength, 1f, load);
        var difference = 0.5f * cylinderStrengths[nextCombustion] + 0.5f * (random.NextSingle() * 2f - 1f);
        var row = RowOfCombustion[nextCombustion];

        pipes[row].Pulse += strength * (1f + current.Unevenness * difference);
        nextCombustion = (nextCombustion + 1) % RowOfCombustion.Length;
    }

    /// <summary>An exhaust pipe that is closed at the engine and open at its end.</summary>
    private sealed class Pipe(int maxDelay)
    {
        private readonly float[] wave = new float[maxDelay];
        private float smoothPulse;
        private float reflected;
        private int position;

        /// <summary>The samples that a wave needs to the open end and back.</summary>
        public int Delay { get; set; }

        /// <summary>The remaining pressure of the last combustions.</summary>
        public float Pulse { get; set; }

        /// <returns>The pressure at the engine side, which has passed the pipe once in reality.</returns>
        public float Advance(float pulseDecay, float pulseRise, float noise)
        {
            Pulse *= pulseDecay;
            smoothPulse += (Pulse - smoothPulse) * pulseRise;

            var returning = wave[(position - Delay + wave.Length) % wave.Length];
            reflected += (returning - reflected) * ReflectionBrightness;
            var pressure = smoothPulse * noise - reflected * Reflection;
            wave[position] = pressure;
            position = (position + 1) % wave.Length;

            return pressure;
        }
    }
}
