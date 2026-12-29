using RacingGame.Simulation.Navigation;

namespace RacingGame.Simulation.Traffic;

/// <summary>Finds places on the streets where a car can appear without the player noticing.</summary>
/// <param name="map">The streets.</param>
/// <param name="world">The world with all cars.</param>
/// <param name="random">Decides which places are tried.</param>
internal sealed class HiddenPlaces(RoadMap map, GameWorld world, Random random)
{
    // A new car needs this much space in meters, and starts this many cross-sections away from junctions.
    private const float FreeDistance = 30f;
    private const int JunctionMargin = 12;

    /// <param name="driver">Who wants to appear.</param>
    /// <param name="player">The place of the player.</param>
    /// <param name="distances">The smallest and the largest distance to the player in meters.</param>
    /// <param name="tries">How many random places are tried.</param>
    /// <param name="canBeSeen">Whether the player may see the place.</param>
    /// <param name="result">The place, only valid if there is one.</param>
    public bool TryFind(
        RouteDriver driver,
        WorldPosition player,
        (float Min, float Max) distances,
        int tries,
        bool canBeSeen,
        out MapPlace result)
    {
        for (var i = 0; i < tries; i++)
        {
            var way = random.Next(map.Ways.Length);
            result = new MapPlace(way, random.Next(map.Ways[way].SampleCount));
            var position = driver.GetPose(result).Position;
            var distance = (position - player).Length();

            if (map.IsStreet(way) && !map.IsDeadEnd(way) &&
                result.Sample >= JunctionMargin && result.Sample < map.Ways[way].SampleCount - JunctionMargin &&
                distance > distances.Min && distance < distances.Max && IsFree(position))
            {
                // Only one look per call, even if there would be a better place.
                return canBeSeen || !Visibility.CanSee(world, player, position);
            }
        }

        result = default;
        return false;
    }

    private bool IsFree(WorldPosition position)
    {
        foreach (var vehicle in world.Vehicles)
        {
            var offset = vehicle.Body.Pose.Position - position;

            if (vehicle.IsActive && offset.LengthSquared() < FreeDistance * FreeDistance)
            {
                return false;
            }
        }

        return true;
    }
}
