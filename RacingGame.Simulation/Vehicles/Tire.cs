namespace RacingGame.Simulation.Vehicles;

internal static class Tire
{
    // The multiple of the peak slip angle at which the tire slides completely.
    private const float SlidingSlip = 3f;

    /// <summary>
    /// Gets the share of the grip that a tire turns into lateral force. It rises to 1 at the peak and then falls
    /// slowly, so the driver feels the limit before the tire slides.
    /// </summary>
    /// <param name="slipAngle">The angle between the direction of the wheel and its movement in radians.</param>
    /// <param name="peakSlipAngle">The angle with the most grip in radians.</param>
    /// <param name="slidingGrip">The share that remains when the tire slides.</param>
    public static float GetLateralShare(float slipAngle, float peakSlipAngle, float slidingGrip)
    {
        var slip = MathF.Abs(slipAngle) / peakSlipAngle;

        if (slip < 1f)
        {
            return slip * (2f - slip);
        }

        var slide = MathF.Min((slip - 1f) / (SlidingSlip - 1f), 1f);
        return float.Lerp(1f, slidingGrip, slide * slide * (3f - 2f * slide));
    }

    /// <param name="lateralShare">The desired share of the grip from 0 to 1.</param>
    /// <returns>The smallest slip angle that reaches it, as a share of the peak slip angle.</returns>
    public static float GetSlip(float lateralShare) => 1f - MathF.Sqrt(1f - lateralShare);
}
