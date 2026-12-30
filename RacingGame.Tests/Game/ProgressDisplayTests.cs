using System.Numerics;
using ImGuiNET;
using NUnit.Framework;
using RacingGame.Hud;
using RacingGame.Simulation;
using RacingGame.Simulation.Buildings;
using RacingGame.Simulation.Crashes;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Police;
using RacingGame.Simulation.Progress;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Streets;
using RacingGame.Simulation.Traffic;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Game;

public sealed class ProgressDisplayTests : HudFixture
{
    [Test]
    public void ShowsMoneyAndTheWayToTheHideoutWithoutAllocations()
    {
        var night = CreateNight(out var player);
        var display = new ProgressDisplay();
        var countWithoutLoot = Draw(display, night, player);

        night.Career.AddEscape(heatLevel: 4);
        var count = Draw(display, night, player);
        Assert.That(count, Is.GreaterThan(countWithoutLoot));

        var allocated = Allocations.StartMeasuring();
        Draw(display, night, player);
        Assert.That(GC.GetAllocatedBytesForCurrentThread() - allocated, Is.Zero);
    }

    [TestCase(0, "0 $")]
    [TestCase(950, "950 $")]
    [TestCase(12050, "12.050 $")]
    [TestCase(1000000, "1.000.000 $")]
    public void MoneyIsEasyToRead(int amount, string expected)
    {
        Assert.That(new HudLine(stackalloc char[16]).AddMoney(amount).Text.ToString(), Is.EqualTo(expected));
    }

    private static Night CreateNight(out Vehicle player)
    {
        var track = Track.CreateCanyon().Files.Load();
        var streets = new StreetNetwork(track.Streets!);
        var map = new RoadMap(streets, new Road(track.Points));
        var settings = TestData.PoliceSettings;
        var start = new VehicleStart(TestData.CarSettings, streets.GetStartPose(), Vector3.Zero);
        var world = new GameWorld(
            [],
            [
                start,
                .. PoliceForce.CreateVehicles(TestData.CarSettings, settings, start.Pose),
                .. Enumerable.Repeat(start, TestData.TrafficSettings.CarCount)
            ],
            [],
            roadside: RoadBlock.CreateBarriers());
        player = world.Vehicles[0];
        var traffic = new CityTraffic(
            map, world, firstVehicle: 1 + PoliceForce.GetCarCount(settings), TestData.TrafficSettings, seed: 1);
        var police = new PoliceForce(
            map,
            world,
            player,
            firstVehicle: 1,
            traffic,
            TestData.TrafficSettings,
            settings,
            TestData.RivalSettings,
            seed: 1);

        var workshop = Workshop.Find(
        [
            new Building(
                BuildingKind.Workshop,
                default,
                Vector3.UnitZ,
                Workshop.HalfWidth,
                Workshop.HalfDepth,
                Workshop.RoofHeight,
                Foundation: 0f,
                Seed: 0)
        ])!;

        return new Night(
            new RiskyDriving(map, world, player),
            police,
            new Takedowns(world, player, firstCivilian: 1, civilianCount: 0),
            new Hideout(workshop, workshop.CreateGate(), player),
            new Career(TestData.ProgressSettings, [], respect: 1200, money: 1234567));
    }

    /// <returns>The number of vertices.</returns>
    private int Draw(ProgressDisplay display, Night night, Vehicle player)
    {
        Begin();
        display.Draw(Canvas, night, boss: null, player.Body.Pose);
        ImGui.Render();

        return ImGui.GetDrawData().TotalVtxCount;
    }
}
