using NUnit.Framework;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Streets;

namespace RacingGame.Tests.Game;

/// <summary>Checks the prototype of the new street network, which has roads above each other.</summary>
public sealed class PrototypeTests
{
    private static readonly Track Track = Track.CreatePrototype();
    private static readonly RacingGame.Editor.TrackData Data = Track.Files.Load();
    private static readonly Road Road = new(Data.Points);
    private static readonly StreetNetwork Streets = new(Data.Streets!);
    private static readonly HeightField Terrain = TerrainFitting.Fit(Data.Terrain, Road, Streets);
    private static readonly PhysicsWorld World = CreateWorld();

    [Test]
    public void EveryRoadIsFree()
    {
        // Higher than any car.
        const float height = 4.5f;

        foreach (var road in GetRoads())
        {
            foreach (ref readonly var sample in road.Samples)
            {
                for (var across = -0.45f; across <= 0.45f; across += 0.15f)
                {
                    var place = sample.Center + sample.Right * (sample.Width * across) + sample.Up * 0.3f;
                    var isBlocked = World.TryCastRay(place, sample.Up, height, out var above);
                    var hasGround = World.TryCastRay(place, -sample.Up, 1f, out var ground);

                    Assert.That(isBlocked, Is.False, $"Blocked after {above.Distance:F1} m at {place}.");
                    Assert.That(hasGround, $"No ground at {place}.");
                    Assert.That(ground.Distance, Is.EqualTo(0.3f).Within(0.12f), $"Something lies on the road at {place}.");
                }
            }
        }
    }

    [Test]
    public void NetworkHasRoomToDrive()
    {
        var map = new RoadMap(Streets, Road);
        var publicWays = Enumerable.Range(0, map.Ways.Length).Where(way => way % 2 == 0 && !map.Ways[way].IsShortcut);
        var lengths = publicWays.Select(way => map.Ways[way].Length).ToArray();

        Assert.That(lengths.Average(), Is.GreaterThan(400f), "Average distance of junctions.");
        Assert.That(
            GetRoads().Max(road => road.Samples.ToArray().Max(sample => sample.Center.Y)) -
            GetRoads().Min(road => road.Samples.ToArray().Min(sample => sample.Center.Y)),
            Is.GreaterThan(80), "Height difference.");
        Assert.That(Streets.Streets.ToArray().Count(street => street.Line.IsShortcut), Is.EqualTo(3));
    }

    [Test]
    public void CiviliansStayOutOfShortcuts()
    {
        var map = new RoadMap(Streets, Road);

        var ways = Enumerable.Range(0, map.Ways.Length).ToArray();

        Assert.That(ways.Where(way => map.Ways[way].IsShortcut), Has.None.Matches<int>(map.IsPublic));
        Assert.That(ways.Where(map.IsPublic).Count(), Is.EqualTo(30), "Both directions of 16 streets without two dead ends.");
    }

    private static Road[] GetRoads() => [Road, .. Streets.Roads];

    private static PhysicsWorld CreateWorld()
    {
        var cover = TunnelCover.Create(Data.Terrain, Terrain, GetRoads());
        Assert.That(cover, Is.Not.Null);
        var blocks = new SceneObjects().With(Track.Blocks, Terrain).Boxes;

        return new PhysicsWorld(
            [.. BridgePillars.Create(GetRoads(), Terrain), .. blocks],
            [],
            [RoadProfile.CreateCollision(Road), Streets.CreateCollision(), cover!.CreateCollision(Data.Terrain)],
            Terrain);
    }
}
