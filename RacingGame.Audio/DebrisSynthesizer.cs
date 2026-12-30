namespace RacingGame.Audio;

/// <summary>Lets panes shatter and wood snap.</summary>
/// <remarks>The members may be used by another thread than the one that renders.</remarks>
public sealed class DebrisSynthesizer : ISynthesizer
{
    // The pane bursts with bright noise above this frequency in Hz.
    private const float LowestBurst = 2600f;
    private const float BurstDecay = 0.07f;
    private const float BurstStrength = 0.7f;

    // Then its pieces hit the ground, fewer and fewer of them. The number per second, and the times in seconds.
    private const float PiecesPerSecond = 90f;
    private const float PiecesDecay = 0.28f;
    private const float LowestPiece = 2400f;
    private const float HighestPiece = 8500f;
    private const float ShortestPiece = 0.012f;
    private const float LongestPiece = 0.05f;
    private const float PieceStrength = 0.2f;

    // Wood tears in several cracks that follow each other quickly, and its trunk thumps.
    private const float CracksPerSecond = 55f;
    private const float CracksDecay = 0.09f;
    private const float CrackDecay = 0.007f;
    private const float CrackStrength = 1.1f;
    private const float HighestCrack = 2300f;
    private const float TrunkFrequency = 165f;
    private const float TrunkDecay = 0.035f;
    private const float TrunkStrength = 0.6f;

    // Everything below is silence.
    private const float MinStrength = 0.0001f;

    private readonly Trigger glass = new();
    private readonly Trigger wood = new();
    private readonly Resonator[] pieces = new Resonator[8];
    private readonly float burstAmount = LowPass.GetAmount(LowestBurst);
    private readonly float crackAmount = LowPass.GetAmount(HighestCrack);
    private readonly float burstDecay = GetDecay(BurstDecay);
    private readonly float piecesDecay = GetDecay(PiecesDecay);
    private readonly float cracksDecay = GetDecay(CracksDecay);
    private readonly float crackDecay = GetDecay(CrackDecay);
    private Noise noise = new(0x9E3779B9);
    private LowPass burstFilter;
    private LowPass crackFilter;
    private Resonator trunk;
    private float burst;
    private float falling;
    private float tearing;
    private float crack;
    private int nextPiece;

    public DebrisSynthesizer()
    {
        trunk.Tune(TrunkFrequency, TrunkDecay);
    }

    /// <param name="strength">From 0 to 1.</param>
    public void ShatterGlass(float strength) => glass.Pull(strength);

    /// <param name="strength">From 0 to 1.</param>
    public void SnapWood(float strength) => wood.Pull(strength);

    public void Render(Span<float> samples)
    {
        var glassStrength = glass.Take();
        burst = MathF.Max(burst, glassStrength);
        falling = MathF.Max(falling, glassStrength);
        var woodStrength = wood.Take();
        tearing = MathF.Max(tearing, woodStrength);
        crack = MathF.Max(crack, woodStrength);
        var thump = woodStrength * TrunkStrength;

        foreach (ref var sample in samples)
        {
            var white = noise.Next();
            var sum = (white - burstFilter.Filter(white, burstAmount)) * burst * BurstStrength;
            var piece = Happens(PiecesPerSecond * falling) ? TunePiece() : -1;

            for (var i = 0; i < pieces.Length; i++)
            {
                sum += pieces[i].Advance(i == piece ? PieceStrength * (0.3f + 0.7f * falling) : 0f);
            }

            if (Happens(CracksPerSecond * tearing))
            {
                crack = MathF.Max(crack, tearing);
            }

            sum += crackFilter.Filter(white, crackAmount) * crack * CrackStrength + trunk.Advance(thump);
            sample = MathF.Tanh(sum);

            thump = 0f;
            burst = Fade(burst, burstDecay);
            falling = Fade(falling, piecesDecay);
            tearing = Fade(tearing, cracksDecay);
            crack = Fade(crack, crackDecay);
        }
    }

    private static float GetDecay(float time) => MathF.Exp(-1f / (time * AudioDevice.SampleRate));

    private static float Fade(float value, float decay) => value > MinStrength ? value * decay : 0f;

    /// <returns>True for a random sample, as often as this per second.</returns>
    private bool Happens(float rate) => rate > 0f && noise.Next() > 1f - 2f * rate / AudioDevice.SampleRate;

    /// <returns>The index of a piece that sounds different from now on.</returns>
    private int TunePiece()
    {
        nextPiece = (nextPiece + 1) % pieces.Length;
        var size = noise.Next() * 0.5f + 0.5f;
        pieces[nextPiece].Tune(
            float.Lerp(HighestPiece, LowestPiece, size), float.Lerp(ShortestPiece, LongestPiece, size));

        return nextPiece;
    }
}
