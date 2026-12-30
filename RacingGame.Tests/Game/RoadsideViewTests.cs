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
    [Test]
    public void AKnockedOverLanternGoesOut()
    {
        StandingObject[] objects =
        [
            CreateObject(RoadsideKind.Lantern, z: -200),
            CreateObject(RoadsideKind.WarningBoard, z: -220),
            CreateObject(RoadsideKind.Lantern, z: -10)
        ];
        var world = CreateWorld(objects);
        var lampObjects = new List<int>();
        var lamps = LampLights.Create(default, objects, [], TestData.AtmosphereSettings, lampObjects);
        Assert.That(lamps, Has.Length.EqualTo(2));
        Assert.That(lampObjects, Is.EqualTo(new[] { 0, 2 }));

        var view = new RoadsideView(world);
        var boxes = new BoxInstance[view.InstanceCapacity];
        var count = view.WriteInstances(default, 1f, boxes);
        Assert.That(boxes.Take(count).Count(box => box.Emission != Vector3.Zero), Is.EqualTo(2));
        Assert.That(FindBroken(world, lampObjects), Is.Zero);

        for (var i = 0; i < 240; i++)
        {
            world.Step();
        }

        Assert.That(world.IsKnockedOver(2));

        // Three pieces of the pole, three of the head and two of the stump replace a pole and the same head.
        Assert.That(view.WriteInstances(default, 1f, boxes), Is.EqualTo(count + 4));
        count += 4;
        Assert.That(boxes.Take(count).Count(box => box.Emission != Vector3.Zero), Is.EqualTo(1));
        Assert.That(FindBroken(world, lampObjects), Is.EqualTo(0b10));
    }

    [Test]
    public void EveryKindFitsIntoItsBoxesAndStandsOnItsPlace([Values] RoadsideKind kind)
    {
        Assume.That(kind, Is.Not.EqualTo(RoadsideKind.SmallTree), "Drawn with the other plants.");
        var view = new RoadsideView(CreateWorld([CreateObject(kind, z: -10)]));
        var boxes = new BoxInstance[RoadsideBoxes.MaxCount];
        var count = RoadsideBoxes.Write(kind, CreateObject(kind, z: 0).Pose, isLit: true, default, boxes);

        Assert.That(view.InstanceCapacity, Is.GreaterThanOrEqualTo(count));

        if (!TestData.IsAboveCars(kind))
        {
            Assert.That(boxes.Take(count).Min(GetLowest), Is.InRange(-0.3f, 0f));
        }
    }

    [Test]
    public void OnlyTheLightOfADistantLampIsDrawn()
    {
        var view = new RoadsideView(CreateWorld(
            [CreateObject(RoadsideKind.StreetLamp, z: -10), CreateObject(RoadsideKind.WarningBoard, z: -10)]));
        var boxes = new BoxInstance[view.InstanceCapacity];

        Assert.That(view.WriteInstances(new WorldPosition(0, 0, 1000), 1f, boxes), Is.EqualTo(1));
        Assert.That(boxes[0].Emission, Is.Not.EqualTo(Vector3.Zero));
    }

    [TestCase(-10)]
    [TestCase(-1000)]
    public void TrafficLightsBlink(double z)
    {
        var view = new RoadsideView(CreateWorld([CreateObject(RoadsideKind.TrafficLight, z)]));
        var boxes = new BoxInstance[view.InstanceCapacity];
        var litCount = 0;
        var stepCount = (int)MathF.Round(11f / PhysicsWorld.TimeStep);

        for (var i = 0; i < stepCount; i++)
        {
            view.Step();
            litCount += boxes.Take(view.WriteInstances(default, 1f, boxes)).Count(box => box.Emission != Vector3.Zero);
        }

        Assert.That(litCount, Is.EqualTo(stepCount / 2).Within(20));
    }

    [TestCase(RoadsideKind.SmallTree)]
    [TestCase(RoadsideKind.CityLantern)]
    [TestCase(RoadsideKind.StreetLamp)]
    [TestCase(RoadsideKind.HarborLamp)]
    [TestCase(RoadsideKind.TrafficLight)]
    public void AStumpStaysInTheGround(RoadsideKind kind)
    {
        var item = CreateObject(kind, z: 0);
        var boxes = new BoxInstance[BrokenBoxes.MaxStumpCount];
        var count = BrokenBoxes.WriteStump(item, default, boxes);

        Assert.That(count, Is.Positive);
        Assert.That(boxes.Take(count).Min(GetLowest), Is.InRange(-0.3f, 0f));
        Assert.That(boxes.Take(count).Max(box => box.Position.Y + box.HalfSize.Y), Is.LessThan(0.7f));
        Assert.That(BrokenBoxes.WriteStump(CreateObject(RoadsideKind.TrashCan, z: 0), default, boxes), Is.Zero);
    }

    [Test]
    public void EveryBrokenKindFitsIntoItsBoxes([Values] RoadsideKind kind)
    {
        var boxes = new BoxInstance[RoadsideBoxes.MaxCount];

        Assert.That(
            BrokenBoxes.Write(kind, CreateObject(kind, z: 0).Pose, default, boxes),
            kind == RoadsideKind.SmallTree ? Is.Zero : Is.Positive);
    }

    [Test]
    public void ThePaneOfABrokenShelterIsGone()
    {
        var pose = CreateObject(RoadsideKind.ShelterWall, z: 0).Pose;
        var whole = new BoxInstance[RoadsideBoxes.MaxCount];
        var broken = new BoxInstance[RoadsideBoxes.MaxCount];
        RoadsideBoxes.Write(RoadsideKind.ShelterWall, pose, isLit: true, default, whole);
        BrokenBoxes.Write(RoadsideKind.ShelterWall, pose, default, broken);

        Assert.That(whole.Any(IsPane));
        Assert.That(broken.Any(IsPane), Is.False);

        static bool IsPane(BoxInstance box) => box.HalfSize is { X: > 1f, Y: > 0.5f };
    }

    private static uint FindBroken(GameWorld world, List<int> lampObjects)
    {
        var brokenLamps = new uint[1];
        LampLights.FindBroken(world, lampObjects, brokenLamps);

        return brokenLamps[0];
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
