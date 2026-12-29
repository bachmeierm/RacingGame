namespace RacingGame.Simulation.Traffic;

/// <summary>
/// Lets one civilian at a time cross a junction. This replaces traffic lights and right of way, and nobody can block
/// each other in the middle.
/// </summary>
internal sealed class JunctionClaims
{
    private const int Nobody = -1;

    // Who is closer to the junction by this distance in meters drives ahead in the same queue.
    private const float QueueDistance = 4f;

    private readonly Claim[] claims;

    public JunctionClaims(int junctionCount)
    {
        claims = new Claim[junctionCount];
        Array.Fill(claims, new Claim(Nobody, Way: 0, Distance: 0f));
    }

    /// <param name="junction">The junction to cross.</param>
    /// <param name="car">Who asks.</param>
    /// <param name="way">The way that leads the car to the junction.</param>
    /// <param name="distance">The distance to the junction in meters.</param>
    /// <returns>True if the junction belongs to the car now.</returns>
    public bool TryClaim(int junction, int car, int way, float distance)
    {
        ref var claim = ref claims[junction];

        // A car at the end of a queue would wait forever for those ahead, who in turn wait for the junction.
        var isBehind = claim.Way == way && claim.Distance > distance + QueueDistance;

        if (claim.Car == Nobody || claim.Car == car || isBehind)
        {
            claim = new Claim(car, way, distance);
        }

        return claim.Car == car;
    }

    public void Release(int junction, int car)
    {
        if (claims[junction].Car == car)
        {
            claims[junction] = claims[junction] with { Car = Nobody };
        }
    }

    private readonly record struct Claim(int Car, int Way, float Distance);
}
