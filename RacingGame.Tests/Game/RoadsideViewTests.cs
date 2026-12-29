using System.Numerics;
using NUnit.Framework;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roadside;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Game;

public sealed class RoadsideViewTests
{
    private readonly SpotLight[] lights = new SpotLight[RoadsideView.MaxLights];

    [Test]
    public void OnlyTheClosestLanternsShineAndNoneAppearsSuddenly()
    {
        var view = new RoadsideView(CreateWorld(
            [.. Enumerable.Range(0, 12).Select(i => CreateObject(RoadsideKind.Lantern, z: -40 * i))]));
        var previous = new Dictionary<int, float>();

        for (var z = 100f; z > -500f; z -= 0.5f)
        {
            var camera = new WorldPosition(3, 2, z);
            var current = new Dictionary<int, float>();
            var count = view.WriteLights(TestData.AtmosphereSettings, camera, lights);

            foreach (var light in lights.AsSpan(0, count))
            {
                current.Add((int)Math.Round((camera + light.Position).Z / -40), light.Color.X);
            }

            for (var i = 0; previous.Count > 0 && i < 12; i++)
            {
                var change = current.GetValueOrDefault(i) - previous.GetValueOrDefault(i);
                Assert.That(MathF.Abs(change), Is.LessThan(0.1f * TestData.AtmosphereSettings.LanternBrightness));
            }

            previous = current;
        }

        Assert.That(previous, Is.Not.Empty);
    }

    [Test]
    public void AKnockedOverLanternGoesOut()
    {
        var world = CreateWorld([CreateObject(RoadsideKind.Lantern, z: -10)]);
        var view = new RoadsideView(world);
        var boxes = new BoxInstance[view.InstanceCapacity];
        var count = view.WriteInstances(default, 1f, boxes);
        Assert.That(boxes.Take(count).Any(box => box.Emission != Vector3.Zero));
        Assert.That(view.WriteLights(TestData.AtmosphereSettings, default, lights), Is.EqualTo(1));

        for (var i = 0; i < 240; i++)
        {
            world.Step();
        }

        Assert.That(world.IsKnockedOver(0));
        Assert.That(view.WriteInstances(default, 1f, boxes), Is.EqualTo(count));
        Assert.That(boxes.Take(count).All(box => box.Emission == Vector3.Zero));
        Assert.That(view.WriteLights(TestData.AtmosphereSettings, default, lights), Is.Zero);
    }

    [Test]
    public void EveryKindFitsIntoItsBoxesAndStandsOnTheGround([Values] RoadsideKind kind)
    {
        var view = new RoadsideView(CreateWorld([CreateObject(kind, z: -10)]));
        var boxes = new BoxInstance[RoadsideBoxes.MaxCount];
        var count = RoadsideBoxes.Write(kind, CreateObject(kind, z: 0).Pose, isLit: true, default, boxes);

        Assert.That(view.InstanceCapacity, Is.GreaterThanOrEqualTo(count));
        Assert.That(boxes.Take(count).Min(GetLowest), Is.InRange(-0.3f, 0f));
    }

    private static float GetLowest(BoxInstance box) => Enumerable.Range(0, 8).Min(corner => (box.Position +
        Vector3.Transform(
            box.HalfSize * new Vector3((corner & 1) * 2 - 1, (corner & 2) - 1, (corner >> 2) * 2 - 1),
            box.Rotation)).Y);

    private static StandingObject CreateObject(RoadsideKind kind, double z) => new(
        kind, new Pose(new WorldPosition(0, StandingObject.GetHalfSize(kind).Y, z), Quaternion.Identity));

    private static GameWorld CreateWorld(StandingObject[] objects)
    {
        var start = new VehicleStart(
            TestData.CarSettings,
            new Pose(new WorldPosition(0, 0.5, 0), Quaternion.Identity),
            new Vector3(0f, 0f, -30f));

        return new GameWorld([], [start], [], roadside: objects);
    }
}
