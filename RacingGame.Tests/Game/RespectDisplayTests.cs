using System.Numerics;
using ImGuiNET;
using NUnit.Framework;
using RacingGame.Hud;
using RacingGame.Simulation;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Police;
using RacingGame.Simulation.Progress;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Streets;
using RacingGame.Simulation.Traffic;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Game;

public sealed class RespectDisplayTests : HudFixture
{
    [Test]
    public void ShowsRespectAndTheWayToTheHideoutWithoutAllocations()
    {
        var night = CreateNight(out var player);
        var display = new RespectDisplay();
        var countWithoutRespect = Draw(display, night, player);

        night.Respect.AddEscape(heatLevel: 4);
        var count = Draw(display, night, player);
        Assert.That(count, Is.GreaterThan(countWithoutRespect));

        var allocated = Allocations.StartMeasuring();
        Draw(display, night, player);
        Assert.That(GC.GetAllocatedBytesForCurrentThread() - allocated, Is.Zero);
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
            map, world, player, firstVehicle: 1, traffic, TestData.TrafficSettings, settings, seed: 1);

        return new Night(
            player,
            new RiskyDriving(map, world, player),
            police,
            new Hideout(map, TestData.RespectSettings),
            new Respect(TestData.RespectSettings, saved: 1200));
    }

    /// <returns>The number of vertices.</returns>
    private int Draw(RespectDisplay display, Night night, Vehicle player)
    {
        Begin();
        display.Draw(Canvas, night, boss: null, player.Body.Pose);
        ImGui.Render();

        return ImGui.GetDrawData().TotalVtxCount;
    }
}
