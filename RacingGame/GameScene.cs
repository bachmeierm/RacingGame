using System.Numerics;
using RacingGame.Cars;
using RacingGame.Effects;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Buildings;
using RacingGame.Simulation.Crashes;
using RacingGame.Simulation.Drivers;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Nature;
using RacingGame.Simulation.Races;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Police;
using RacingGame.Simulation.Progress;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Roadside;
using RacingGame.Simulation.Streets;
using RacingGame.Simulation.Traffic;
using RacingGame.Simulation.Vehicles;

namespace RacingGame;

/// <summary>The simulated world and how everything except the road, the terrain and nature looks.</summary>
internal sealed class GameScene
{
    public const string CanyonName = "Süd-Canyon";

    /// <summary>The index of the player in the vehicles of the world.</summary>
    public const int PlayerIndex = 0;

    private const int OpponentIndex = 1;
    private const int FirstStreetRacerIndex = 2;

    // Like the torches. From further away, the light of the opponent on the road is not visible any more.
    private const float MaxLightDistance = 450f;

    // The lamps of the other police cars only glow, because each light costs time in every pixel.
    private const int MaxLitPoliceCars = 2;
    private const int MaxLitPoliceCarsOnLowQuality = 1;

    // The same goes for the opponents in the city, whose lamps only matter close to the player, in meters.
    private const int MaxLitStreetRacers = 2;
    private const int MaxLitStreetRacersOnLowQuality = 1;
    private const float MaxStreetRacerLightDistance = 80f;

    // After a crash in the city, the player drives on at the first place in their lane without another car this close in
    // meters. It is not further away than this many samples of the street.
    private const float RestartDistance = 9f;
    private const int MaxRestartSamples = 60;

    private const int SpikeStripCount = 1;
    private const float SpikeStripHeight = 0.05f;

    private const int BossMarkerCount = 1;

    // The light below the car of the player and how far it reaches in meters.
    private const int UnderglowCount = 1;
    private const float UnderglowRange = 4f;
    private const float UnderglowBrightness = 60f;

    // The same traffic after every start makes problems repeatable.
    private const int TrafficSeed = 1;

    private static readonly Vector3 PylonColor = new(0.9f, 0.08f, 0.25f);
    private static readonly Vector3 OpponentColor = new(0.38f, 0.015f, 0.02f);
    private static readonly CarLook[] StreetRacerLooks =
    [
        new(CarModel.Rival, new Vector3(0.42f, 0.2f, 0.01f), HasLights: true),
        new(CarModel.Player, new Vector3(0.05f, 0.3f, 0.08f), HasLights: true),
        new(CarModel.Player, new Vector3(0.45f, 0.45f, 0.48f), HasLights: true)
    ];

    private static readonly Vector3 PoliceColor = new(0.2f, 0.22f, 0.26f);
    private static readonly Vector3 ParkedCarColor = new(0.45f, 0.45f, 0.5f);

    private static readonly Vector3[] TrafficColors =
    [
        new(0.55f, 0.55f, 0.55f),
        new(0.03f, 0.03f, 0.035f),
        new(0.2f, 0.22f, 0.25f),
        new(0.3f, 0.04f, 0.03f),
        new(0.05f, 0.12f, 0.16f),
        new(0.35f, 0.28f, 0.16f)
    ];

    private readonly Road road;
    private readonly SceneObjects objects;
    private readonly RoadsideView roadsideView;
    private readonly SpotLight[] lights;
    private readonly int racerCount;
    private readonly int streetRacerCount;
    private readonly int trafficCount;
    private readonly int policeCount;
    private readonly CityTraffic? traffic;
    private readonly StreetNetwork? streets;
    private readonly Exhaust[] exhausts;
    private readonly ParticleInstance[] flames;
    private BoxInstance[] instances = [];
    private BoxInstance[] railBeams = [];

    // The guardrails of an edited road that is not part of the world yet.
    private RailPart[]? previewedRails;

    /// <param name="carSettings">How all cars drive.</param>
    /// <param name="barrierSettings">What guardrails withstand.</param>
    /// <param name="road">The road, already cut into the terrain.</param>
    /// <param name="terrain">The landscape.</param>
    /// <param name="objects">What else there is.</param>
    /// <param name="roadside">What stands beside the road.</param>
    /// <param name="nature">The plants and rocks. This class only lets cars hit them.</param>
    /// <param name="streets">The streets of the city, or null without one.</param>
    /// <param name="buildings">The buildings of the city.</param>
    /// <param name="playerStart">Where the player starts.</param>
    /// <param name="exhaustSettings">The flames of the cars that drive.</param>
    /// <param name="opponentSettings">How the opponent drives, or null if there is none.</param>
    /// <param name="duelSettings">The rules of a duel, only needed with an opponent.</param>
    /// <param name="torchSettings">The torches at start and finish of a duel, only needed with an opponent.</param>
    /// <param name="trafficSettings">The traffic in the city, or null if there is none.</param>
    /// <param name="policeSettings">The police, which needs traffic, or null if there is none.</param>
    /// <param name="streetRaceSettings">The rules of the races in the city, or null if there are none.</param>
    /// <param name="streetRacePlans">The races in the city.</param>
    /// <param name="career">Receives what the player earns with traffic and police, or null for nothing.</param>
    /// <param name="opponentCarSettings">The car of the opponent, or null for the same as all others.</param>
    /// <param name="hasBoss">
    /// Whether the opponent is Mara, who waits at the foot of the canyon. Otherwise, it always drives next to the
    /// player.
    /// </param>
    /// <param name="roadName">The name of the road that leads to the city.</param>
    /// <param name="hidingPlaces">Where the player escapes from the police sooner. Their walls are not included.</param>
    /// <param name="crashSettings">When the player crashes, or null if they never do.</param>
    /// <param name="rivalSettings">What the police and the opponents in the city withstand. Needed for both.</param>
    public GameScene(
        VehicleSettings carSettings,
        BarrierSettings barrierSettings,
        Road road,
        HeightField terrain,
        SceneObjects objects,
        ReadOnlySpan<StandingObject> roadside,
        ReadOnlySpan<PlacedNature> nature,
        StreetNetwork? streets,
        ReadOnlySpan<Building> buildings,
        Pose playerStart,
        ExhaustSettings exhaustSettings,
        DriverSettings? opponentSettings = null,
        DuelSettings? duelSettings = null,
        TorchSettings? torchSettings = null,
        TrafficSettings? trafficSettings = null,
        PoliceSettings? policeSettings = null,
        StreetRaceSettings? streetRaceSettings = null,
        StreetRacePlan[]? streetRacePlans = null,
        Career? career = null,
        VehicleSettings? opponentCarSettings = null,
        bool hasBoss = false,
        string roadName = CanyonName,
        HidingPlace[]? hidingPlaces = null,
        CrashSettings? crashSettings = null,
        RivalSettings? rivalSettings = null)
    {
        this.road = road;
        this.streets = streets;
        Surroundings = new StreetSurroundings(streets);
        this.objects = objects;
        streetRacerCount = streets == null || trafficSettings == null || opponentSettings == null ||
                           streetRaceSettings == null
            ? 0
            : StreetRaces.MaxOpponentCount;
        racerCount = (opponentSettings == null ? OpponentIndex : FirstStreetRacerIndex) + streetRacerCount;
        trafficCount = streets == null || trafficSettings == null ? 0 : trafficSettings.CarCount;
        policeCount = trafficCount == 0 || policeSettings == null ? 0 : PoliceForce.GetCarCount(policeSettings);

        VehicleStart[] cars =
        [
            new VehicleStart(carSettings, playerStart, Vector3.Zero),
            .. opponentSettings == null ? [] : GetOpponentStart(opponentCarSettings ?? carSettings, road, playerStart),
            .. Enumerable.Repeat(
                new VehicleStart(carSettings, playerStart, Vector3.Zero), streetRacerCount + trafficCount),
            .. policeCount == 0 ? [] : PoliceForce.CreateVehicles(carSettings, policeSettings!, playerStart),
            .. objects.ParkedCars.Select(pose => new VehicleStart(carSettings, pose, Vector3.Zero))
        ];

        // Only somebody with a career has something to do there.
        var workshop = career == null || policeCount == 0 ? null : Workshop.Find(buildings);
        var gate = workshop?.CreateGate();

        World = new GameWorld(
            objects.Boxes,
            cars,
            objects.Pylons,
            [
                RoadProfile.CreateCollision(road),
                .. CreateCityCollision(streets, buildings),
                .. objects.Collisions,
                .. NatureCollision.Create(nature),
                .. gate == null ? [] : new[] { gate }
            ],
            terrain,
            BreakableRails.CreateParts(road),
            barrierSettings,
            [
                .. roadside,
                .. CreateSmallTrees(nature),
                .. policeCount == 0 ? [] : RoadBlock.CreateBarriers()
            ]);
        FirstSmallTree = roadside.Length;
        roadsideView = new RoadsideView(World);
        lights = new SpotLight[
            (racerCount + MaxLitPoliceCars) * (CarLights.Count + 1) + Torches.Count + UnderglowCount];
        exhausts = new Exhaust[racerCount];
        flames = new ParticleInstance[racerCount * Exhaust.MaxFlameCount];

        for (var i = 0; i < racerCount; i++)
        {
            exhausts[i] = new Exhaust(World.Vehicles[i], exhaustSettings);
        }

        if (opponentSettings != null)
        {
            ArgumentNullException.ThrowIfNull(duelSettings);
            ArgumentNullException.ThrowIfNull(torchSettings);
            Race = new Race(road, World, Player, World.Vehicles[OpponentIndex], opponentSettings, duelSettings);
            Torches = new Torches(road, Race, torchSettings);
        }

        RoadMap? map = null;

        if (streets != null && trafficSettings != null)
        {
            map = new RoadMap(streets, road, roadName);
            Location = new PlayerLocation(map, Player);
            Guide = new RouteGuide(Location);
            traffic = new CityTraffic(map, World, racerCount, trafficSettings, TrafficSeed);
            RiskyDriving = new RiskyDriving(map, World, Player);
            Takedowns = new Takedowns(World, Player, racerCount, trafficCount);

            if (policeSettings != null && policeCount > 0)
            {
                Police = new PoliceForce(
                    map,
                    World,
                    Player,
                    racerCount + trafficCount,
                    traffic,
                    trafficSettings,
                    policeSettings,
                    rivalSettings ?? throw new ArgumentNullException(nameof(rivalSettings)),
                    TrafficSeed)
                {
                    Takedowns = Takedowns,
                    HidingPlaces = hidingPlaces ?? [],
                    Breakers = new PursuitBreakers(World)
                };

                if (career != null)
                {
                    var hideout = workshop == null || gate == null
                        ? throw new ArgumentException("The city has no workshop.")
                        : new Hideout(workshop, gate, Player);
                    Night = new Night(RiskyDriving, Police, Takedowns, hideout, career);
                }
            }

            if (streetRacerCount > 0)
            {
                StreetRaces = new StreetRaces(
                    map,
                    World,
                    Player,
                    World.Vehicles.Slice(FirstStreetRacerIndex, streetRacerCount),
                    CreateEvents(map, streetRacePlans ?? []),
                    streetRaceSettings!,
                    rivalSettings ?? throw new ArgumentNullException(nameof(rivalSettings)),
                    hasBoss ? World.Vehicles[OpponentIndex] : null)
                {
                    Takedowns = Takedowns
                };
            }
        }

        if (Race != null && hasBoss)
        {
            ArgumentNullException.ThrowIfNull(career);
            Boss = new Boss(road, Race, StreetRaces, map, Player, World.Vehicles[OpponentIndex], career);
        }

        BodyDamage = new BodyDamage(World.Vehicles.Length);
        Crash = crashSettings == null ? null : new PlayerCrash(World, Player, crashSettings)
        {
            Takedowns = Takedowns
        };
        Autopilot = map == null || Crash == null ? null : new Autopilot(map, World, Player, StreetRaces, Crash);
        ResizeInstances(World.RailParts);
    }

    public GameWorld World { get; }

    /// <summary>
    /// The index of the first small tree in the roadside of the world. The others follow in the order of the plants.
    /// </summary>
    public int FirstSmallTree { get; }

    /// <summary>What happens to the player after a hard impact, or null if nothing does.</summary>
    public PlayerCrash? Crash { get; }

    /// <summary>Drives for the player while they watch something else, or null without a city.</summary>
    public Autopilot? Autopilot { get; }

    /// <summary>Whom the player has wrecked, or null without a city.</summary>
    public Takedowns? Takedowns { get; }

    /// <summary>What the paint of the cars mirrors.</summary>
    public StreetSurroundings Surroundings { get; }

    /// <summary>Where the player is on the map, or null without a city.</summary>
    public PlayerLocation? Location { get; }

    /// <summary>The way to the finish of a race, or null without a city.</summary>
    public RouteGuide? Guide { get; }

    /// <summary>The opponent in the canyon, or null if there is none.</summary>
    public Vehicle? Opponent => Race == null ? null : World.Vehicles[OpponentIndex];

    /// <summary>The race against the opponent, or null if there is none.</summary>
    public Race? Race { get; }

    /// <summary>What the player risks in the traffic, or null without traffic.</summary>
    public RiskyDriving? RiskyDriving { get; }

    /// <summary>The police, or null if there is none.</summary>
    public PoliceForce? Police { get; }

    /// <summary>The races through the city, or null if there are none.</summary>
    public StreetRaces? StreetRaces { get; }

    /// <summary>Mara, or null if the opponent is somebody else.</summary>
    public Boss? Boss { get; }

    /// <summary>What the player earns in the city, or null if there is nothing.</summary>
    public Night? Night { get; }

    /// <summary>The police cars. Only some of them are active.</summary>
    public ReadOnlySpan<PoliceCar> PoliceCars => Police == null ? [] : Police.Cars;

    /// <summary>The cars of the traffic. Only some of them are active.</summary>
    public ReadOnlySpan<Vehicle> TrafficCars => World.Vehicles.Slice(racerCount, trafficCount);

    /// <summary>The torches of the race, or null if there is none.</summary>
    public Torches? Torches { get; }

    /// <summary>Can be replaced at any time.</summary>
    public ExhaustSettings ExhaustSettings
    {
        set
        {
            foreach (var exhaust in exhausts)
            {
                exhaust.Settings = value;
            }
        }
    }

    /// <summary>The exhausts of the cars that drive, which are the first vehicles of the world.</summary>
    public ReadOnlySpan<Exhaust> Exhausts => exhausts;

    public Vehicle Player => World.Vehicles[PlayerIndex];

    /// <summary>What the cars look like after their impacts.</summary>
    public BodyDamage BodyDamage { get; }

    /// <summary>Can change at any time.</summary>
    public PlayerCarLook PlayerLook { get; set; } = PlayerCarLook.Stock;

    /// <param name="index">The index in the vehicles of the world.</param>
    public CarLook GetCarLook(int index)
    {
        if (index == PlayerIndex)
        {
            return new CarLook(
                CarModel.Player,
                PaintColor.GetColor(PlayerLook.Style),
                HasLights: true,
                PaintColor.GetGloss(PlayerLook.Style));
        }

        if (index < racerCount)
        {
            return index == OpponentIndex
                ? new CarLook(CarModel.Rival, OpponentColor, HasLights: true)
                : StreetRacerLooks[index - FirstStreetRacerIndex];
        }

        if (index < racerCount + trafficCount)
        {
            return new CarLook(CarModel.Traffic, TrafficColors[index % TrafficColors.Length], HasLights: true);
        }

        if (index < racerCount + trafficCount + policeCount)
        {
            var car = PoliceCars[index - racerCount - trafficCount];
            return new CarLook(car.IsSuv ? CarModel.Suv : CarModel.Patrol, PoliceColor, HasLights: !car.IsWrecked);
        }

        return new CarLook(CarModel.Player, ParkedCarColor, HasLights: false);
    }

    private static List<TriangleMesh> CreateCityCollision(StreetNetwork? streets, ReadOnlySpan<Building> buildings)
    {
        var result = new List<TriangleMesh>();

        if (streets != null)
        {
            result.Add(streets.CreateCollision());
        }

        if (BuildingCollision.Create(buildings) is { } collision)
        {
            result.Add(collision);
        }

        return result;
    }

    /// <summary>Advances the world by one step.</summary>
    /// <returns>
    /// True if the player was moved, because the police has caught them, because they have entered the workshop,
    /// because the duel begins, or because a crash is over.
    /// </returns>
    public bool Step()
    {
        var wasMovedByBoss = Boss?.Step() == true;

        if (Boss == null)
        {
            Race?.Update();
        }

        var hasWonStreetRace = StreetRaces?.Step() == true;
        traffic?.Step(Player.Body.Pose.Position);

        // Duels are not disturbed.
        var isDuel = Race is { Duel: not null } || Boss is { Entrance: not null };
        var pursuit = Police?.Step(isOnDuty: !isDuel) ?? PursuitEvent.None;
        var isCaught = pursuit == PursuitEvent.Caught;
        Crash?.Control();
        Autopilot?.Step();

        if (isCaught)
        {
            StreetRaces?.Current?.Lose();
            Player.Reset(streets!.GetStartPose(), Vector3.Zero);
        }

        World.Step();
        roadsideView.Step();
        BodyDamage.Step(World.Vehicles);
        var isCrashOver = Crash?.Step() == true;

        if (isCrashOver)
        {
            EndCrash();
        }

        Police?.Breakers?.Step();
        Takedowns?.Step();
        World.RestoreDistantRoadside(Player.Body.Pose.Position);

        if (Location?.Step() == true)
        {
            Guide!.Update(Race, StreetRaces?.Current);
        }

        RiskyDriving?.Step();
        var hasEntered = Night?.Step(pursuit, IsInRace) == true;

        if (hasWonStreetRace)
        {
            Night?.Career.WinRace(StreetRaces!.CurrentEvent!.Plan);
        }

        if (IsInWorkshop)
        {
            RepairCar();
        }

        return isCaught || hasEntered || wasMovedByBoss || isCrashOver;
    }

    private void EndCrash()
    {
        if (Crash!.IsWrecked)
        {
            ReplaceWreck();
        }
        else
        {
            PutBackOnRoad();
        }

        Crash.End();
    }

    /// <summary>The player loses everything that is not decided or safe yet, and gets a repaired car.</summary>
    private void ReplaceWreck()
    {
        if (StreetRaces?.Current is { Phase: not StreetRacePhase.Finished } streetRace)
        {
            streetRace.Lose();
        }

        if (Race is { Duel: not null })
        {
            GiveUpRace();
        }

        Police?.EndPursuit();

        if (Night != null)
        {
            Night.LoseCar();
        }
        else if (streets != null)
        {
            Player.Reset(streets.GetStartPose(), Vector3.Zero);
        }
        else
        {
            TryRecoverPlayer();
        }

        RepairCar();
    }

    private void RepairCar()
    {
        Crash?.Repair();
        BodyDamage.Repair(PlayerIndex);
    }

    /// <summary>Lets the player drive on near the place of the crash.</summary>
    private void PutBackOnRoad()
    {
        var isOnCanyon = road.Samples[road.FindClosestSample(Crash!.Position)].IsOnSurface(Crash.Position);
        var pose = Location == null || isOnCanyon ? null : FindRestart(Location.Map);

        if (pose == null)
        {
            TryRecoverPlayer();
            pose = Player.Body.Pose;
        }

        var forward = Vector3.Transform(-Vector3.UnitZ, pose.Value.Orientation);
        Player.Reset(pose.Value, forward * (Crash.Settings.RestartKmh / 3.6f));
    }

    /// <returns>The next free place in the right lane, or null if there is none.</returns>
    private Pose? FindRestart(RoadMap map)
    {
        var place = map.Find(Crash!.Position, Crash.Direction);
        var way = map.Ways[place.Way];

        for (var i = place.Sample; i < Math.Min(place.Sample + MaxRestartSamples, way.SampleCount); i++)
        {
            var sample = way.GetSample(i);
            var pose = sample.GetPose(Vehicle.RecoveryHeight);
            pose = pose with { Position = pose.Position + sample.Right * (sample.Width / 4f) };

            if (IsFree(pose.Position))
            {
                return pose;
            }
        }

        return null;
    }

    private bool IsFree(WorldPosition position)
    {
        foreach (var vehicle in World.Vehicles)
        {
            if (vehicle != Player && vehicle.IsActive &&
                (vehicle.Body.Pose.Position - position).Length() < RestartDistance)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Starts a race in the city if the player stands at its start, otherwise a duel or its next round. Skips the intro
    /// of a race in the city and gives a running one up. During a pursuit, no race can start.
    /// </summary>
    /// <returns>True if the player was moved.</returns>
    public bool TryStartRace()
    {
        if (IsInWorkshop)
        {
            return false;
        }

        if (StreetRaces?.Current is { } race)
        {
            if (race.Phase == StreetRacePhase.Intro)
            {
                race.SkipIntro();
            }
            else
            {
                race.Lose();
            }

            return false;
        }

        if (Police is { Pursuit.State: not PursuitState.None })
        {
            return false;
        }

        if (StreetRaces is { OfferedEvent: not null })
        {
            return StreetRaces.TryStart();
        }

        return Boss?.TryContinue() ?? Race?.Continue() == true;
    }

    /// <returns>
    /// All races that the streets still allow. The others must not keep the editor from starting.
    /// </returns>
    private static StreetRaceEvent[] CreateEvents(RoadMap map, StreetRacePlan[] plans)
    {
        var result = new List<StreetRaceEvent>();

        foreach (var plan in plans)
        {
            try
            {
                result.Add(StreetRaceEvent.Create(map, plan));
            }
            catch (ArgumentException exception)
            {
                Console.Error.WriteLine($"The race {plan.Name} is missing: {exception.Message}");
            }
        }

        return [.. result];
    }

    /// <summary>Lets the cars backfire. Must be called after every step.</summary>
    /// <param name="particles">Receives the sparks.</param>
    public void StepExhausts(ParticleSystem particles)
    {
        foreach (var exhaust in exhausts)
        {
            exhaust.Step(particles);
        }
    }

    /// <summary>Whether the camera shows the cars at the start of a race in the city.</summary>
    public bool IsInIntro => StreetRaces?.Current is { Phase: StreetRacePhase.Intro };

    /// <summary>Whether the car stands in the workshop and does not drive.</summary>
    public bool IsInWorkshop => Night is { Hideout.IsOccupied: true };

    /// <summary>Whether a race in the city or a duel is not decided yet.</summary>
    public bool IsInRace =>
        StreetRaces?.Current is { Phase: not StreetRacePhase.Finished } ||
        Race?.Duel is { Phase: not DuelPhase.Finished } ||
        Boss is { Entrance: not null };

    /// <summary>Whether the race can start again. The police does not wait for that.</summary>
    public bool CanRestartRace =>
        IsInRace && Boss is not { Entrance: not null } && Police is not { Pursuit.State: not PursuitState.None } &&
        (StreetRaces?.Current == null || StreetRaces.CanRestart);

    /// <summary>Starts the current race again. Allocates memory.</summary>
    public void RestartRace()
    {
        if (StreetRaces?.Current != null)
        {
            StreetRaces.Restart();
        }
        else
        {
            Race?.Restart();
        }
    }

    /// <summary>Ends the current race without a winner.</summary>
    /// <returns>True if the player was moved.</returns>
    public bool GiveUpRace()
    {
        if (StreetRaces?.Current is { } streetRace)
        {
            streetRace.Lose();
            return false;
        }

        if (Boss != null)
        {
            Boss.GiveUp();
        }
        else
        {
            Race?.GiveUp();
        }

        return true;
    }

    /// <summary>Leads the player to a place, or stops that with null.</summary>
    public void SetTarget(WorldPosition? position)
    {
        Guide?.SetTarget(position);
        Guide?.Update(Race, StreetRaces?.Current);
    }

    /// <summary>
    /// Puts the player back on the road where they left it, facing its end. Away from the road, the car only gets back
    /// on its wheels. The opponent waits next to this place again and the track is restored, except in a round of a
    /// duel.
    /// </summary>
    /// <returns>False if the player must not recover now.</returns>
    public bool TryRecoverPlayer()
    {
        if (IsInWorkshop || Boss is { Entrance: not null } || Race is { CanRecover: false } ||
            StreetRaces?.Current is { IsWaiting: true })
        {
            return false;
        }

        var position = Player.LastFirmPosition;
        var closestIndex = road.FindClosestSample(position);
        ref readonly var closest = ref road.Samples[closestIndex];

        if (closest.IsOnSurface(position))
        {
            Player.Reset(closest.GetPose(Vehicle.RecoveryHeight), Vector3.Zero);
        }
        else
        {
            Player.Recover();
        }

        if (StreetRaces?.Current != null)
        {
            // The opponents drive on.
        }
        else if (Boss != null)
        {
            Boss.OnPlayerRecovered(closestIndex);
        }
        else if (Race != null)
        {
            Race.OnPlayerRecovered(closestIndex);
        }
        else
        {
            World.RestoreTrack();
        }

        return true;
    }

    /// <summary>Shows an intact track instead of guardrails and objects in the world. Allocates memory.</summary>
    public void PreviewTrack(Road road, StandingObject[] roadside)
    {
        previewedRails = BreakableRails.CreateParts(road);
        roadsideView.Preview(roadside);
        ResizeInstances(previewedRails);
    }

    /// <param name="vehicle">The index in <see cref="GameWorld.Vehicles"/>.</param>
    /// <param name="wheel">The index of the wheel.</param>
    /// <returns>True if the car is a wreck and has lost the wheel.</returns>
    public bool HasLostWheel(int vehicle, int wheel) =>
        IsWrecked(vehicle) &&
        World.Fragments.Contains(new Fragment(FragmentKind.CarPart, CarDebris.GetWheelIndex(vehicle, wheel)));

    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="interpolationAmount">The time between the last two steps of the simulation, from 0 to 1.</param>
    /// <returns>
    /// The boxes relative to the camera, including the posts of breakable guardrails. Only valid until the next call.
    /// </returns>
    public ReadOnlySpan<BoxInstance> CreateInstances(WorldPosition cameraPosition, float interpolationAmount)
    {
        for (var i = 0; i < objects.Boxes.Length; i++)
        {
            ref readonly var box = ref objects.Boxes[i];
            instances[i] = CreateInstance(box.Pose, box.HalfSize, objects.BoxColors[i], cameraPosition);
        }

        var next = objects.Boxes.Length;

        for (var i = 0; i < World.Props.Length; i++)
        {
            var pose = World.GetInterpolatedPropPose(i, interpolationAmount);
            instances[next++] = CreateInstance(pose, SceneObjects.PylonHalfSize, PylonColor, cameraPosition);
        }

        if (Torches != null)
        {
            Torches.WriteInstances(cameraPosition, instances.AsSpan(next, Torches.Count));
            next += Torches.Count;
        }

        next += roadsideView.WriteInstances(cameraPosition, interpolationAmount, instances.AsSpan(next));
        next += AddRailParts(arePosts: true, cameraPosition, interpolationAmount, instances.AsSpan(next));
        next += AddCarParts(cameraPosition, interpolationAmount, instances.AsSpan(next));

        if (Police?.RoadBlock.Spikes is { } spikes)
        {
            instances[next++] = CreateSpikes(spikes, cameraPosition);
        }

        if (Night != null)
        {
            next += HideoutView.Write(Night.Hideout, cameraPosition, instances.AsSpan(next));
        }

        if (Boss is { Career.IsDuelUnlocked: true, IsWaiting: true })
        {
            instances[next++] = GlowingPost.CreateBeam(
                Boss.Position - cameraPosition, Quaternion.Identity, StreetRaceMarkers.BossGlow);
        }

        if (StreetRaces != null)
        {
            next += StreetRaceMarkers.Write(StreetRaces, cameraPosition, instances.AsSpan(next));
        }

        return instances.AsSpan(0, next);
    }

    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="interpolationAmount">The time between the last two steps of the simulation, from 0 to 1.</param>
    /// <returns>
    /// The beams of the breakable guardrails relative to the camera. Only valid until the next call.
    /// </returns>
    public ReadOnlySpan<BoxInstance> CreateRailBeams(WorldPosition cameraPosition, float interpolationAmount) =>
        railBeams.AsSpan(0, AddRailParts(arePosts: false, cameraPosition, interpolationAmount, railBeams));

    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="interpolationAmount">The time between the last two steps of the simulation, from 0 to 1.</param>
    /// <returns>The flames of the exhausts relative to the camera. Only valid until the next call.</returns>
    public ReadOnlySpan<ParticleInstance> CreateFlames(WorldPosition cameraPosition, float interpolationAmount)
    {
        var count = 0;

        foreach (var exhaust in exhausts)
        {
            count += exhaust.WriteFlames(cameraPosition, interpolationAmount, flames.AsSpan(count));
        }

        return flames.AsSpan(0, count);
    }

    /// <param name="settings">How bright the lights are.</param>
    /// <param name="quality">Low quality has fewer lights.</param>
    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="interpolationAmount">The time between the last two steps of the simulation, from 0 to 1.</param>
    /// <returns>
    /// The lights that move, relative to the camera, those of the player first. Only valid until the next call.
    /// </returns>
    public ReadOnlySpan<SpotLight> CreateLights(
        AtmosphereSettings settings,
        GraphicsQuality quality,
        WorldPosition cameraPosition,
        float interpolationAmount)
    {
        var isHighQuality = quality >= GraphicsQuality.High;
        var maxLitPoliceCars = isHighQuality ? MaxLitPoliceCars : MaxLitPoliceCarsOnLowQuality;
        var maxLitStreetRacers = isHighQuality ? MaxLitStreetRacers : MaxLitStreetRacersOnLowQuality;

        // The lamps of the traffic only glow. Each light costs time in every pixel, and the streets are bright.
        var count = 0;

        for (var i = 0; i < racerCount; i++)
        {
            var vehicle = World.Vehicles[i];
            var hasLight = i < FirstStreetRacerIndex
                ? i == PlayerIndex || (vehicle.Body.Pose.Position - cameraPosition).Length() < MaxLightDistance
                : IsLitStreetRacer(vehicle, maxLitStreetRacers);

            if (hasLight)
            {
                CarLights.Write(
                    vehicle, settings, cameraPosition, interpolationAmount, lights.AsSpan(count, CarLights.Count));
                count += CarLights.Count;
            }
        }

        foreach (var exhaust in exhausts)
        {
            if (exhaust.TryGetLight(cameraPosition, interpolationAmount, out var light))
            {
                lights[count++] = light;
            }
        }

        if (PlayerLook.Style.Underglow > 0)
        {
            // From the middle of the car, where it reaches the street on all sides but not the seats or the walls.
            lights[count++] = new SpotLight(
                Player.GetInterpolatedPose(interpolationAmount).Position - cameraPosition,
                -Vector3.UnitY,
                PlayerCarParts.UnderglowColors[PlayerLook.Style.Underglow] * UnderglowBrightness,
                UnderglowRange,
                OuterCosine: 0.1f,
                InnerCosine: 0.55f);
        }

        count += Torches?.WriteLights(cameraPosition, lights.AsSpan(count)) ?? 0;

        foreach (var car in PoliceCars)
        {
            if (Police!.GetAlarmRank(car) < maxLitPoliceCars &&
                PoliceBeacons.TryGetLight(car, cameraPosition, interpolationAmount, out var beaconLight))
            {
                CarLights.Write(
                    car.Vehicle, settings, cameraPosition, interpolationAmount, lights.AsSpan(count, CarLights.Count));
                count += CarLights.Count;
                lights[count++] = beaconLight;
            }
        }

        return lights.AsSpan(0, count);
    }

    /// <returns>True if the car belongs to the closest opponents in the city.</returns>
    private bool IsLitStreetRacer(Vehicle racer, int maxCount)
    {
        var distance = GetDistance(racer);
        var closerCount = 0;

        foreach (var other in StreetRaces!.Opponents)
        {
            closerCount += other.IsActive && GetDistance(other) < distance ? 1 : 0;
        }

        return racer.IsActive && distance < MaxStreetRacerLightDistance && closerCount < maxCount;

        float GetDistance(Vehicle vehicle) => (vehicle.Body.Pose.Position - Player.Body.Pose.Position).Length();
    }

    private static VehicleStart[] GetOpponentStart(VehicleSettings settings, Road road, in Pose player) =>
        [
            new VehicleStart(
                settings,
                Race.GetOpponentPose(road, road.FindClosestSample(player.Position), isBehind: false),
                Vector3.Zero)
        ];

    private static List<StandingObject> CreateSmallTrees(ReadOnlySpan<PlacedNature> nature)
    {
        var result = new List<StandingObject>();

        foreach (ref readonly var item in nature)
        {
            if (item.IsSmallTree)
            {
                result.Add(item.CreateTrunk());
            }
        }

        return result;
    }

    /// <summary>Adds either the posts or the beams of the breakable guardrails, no matter whether broken.</summary>
    /// <returns>Their number.</returns>
    private int AddRailParts(
        bool arePosts,
        WorldPosition cameraPosition,
        float interpolationAmount,
        Span<BoxInstance> target)
    {
        var count = 0;

        foreach (ref readonly var part in previewedRails ?? World.RailParts)
        {
            if (part.IsPost == arePosts && (previewedRails != null || !World.IsBroken(part)))
            {
                target[count++] = RailBoxes.CreateInstance(part, part.Pose, cameraPosition);
            }
        }

        for (var i = 0; previewedRails == null && i < World.Fragments.Length; i++)
        {
            ref readonly var fragment = ref World.Fragments[i];

            if (fragment.Kind != FragmentKind.RailPart)
            {
                continue;
            }

            ref readonly var part = ref World.RailParts[fragment.Index];

            if (part.IsPost == arePosts)
            {
                var pose = World.GetInterpolatedFragmentPose(i, interpolationAmount);
                target[count++] = RailBoxes.CreateInstance(part, pose, cameraPosition);
            }
        }

        return count;
    }

    /// <summary>Adds what fell off cars, except for wheels.</summary>
    /// <returns>The number of parts.</returns>
    private int AddCarParts(WorldPosition cameraPosition, float interpolationAmount, Span<BoxInstance> target)
    {
        var count = 0;

        for (var i = 0; i < World.Fragments.Length; i++)
        {
            ref readonly var fragment = ref World.Fragments[i];

            if (fragment.Kind == FragmentKind.CarPart && !CarDebris.IsWheel(fragment.Index))
            {
                target[count++] = CreateInstance(
                    World.GetInterpolatedFragmentPose(i, interpolationAmount),
                    CarDebris.GetHalfSize(fragment.Index),
                    GetCarLook(CarDebris.GetVehicle(fragment.Index)).Color,
                    cameraPosition);
            }
        }

        return count;
    }

    private bool IsWrecked(int index)
    {
        if (index == PlayerIndex)
        {
            return Crash?.IsWrecked == true;
        }

        var vehicle = World.Vehicles[index];

        foreach (var car in PoliceCars)
        {
            if (car.Vehicle == vehicle)
            {
                return car.IsWrecked;
            }
        }

        return StreetRaces != null && StreetRaces.Opponents.IndexOf(vehicle) is >= 0 and var opponent &&
               StreetRaces.GetDamage(opponent) >= 1f;
    }

    private void ResizeInstances(ReadOnlySpan<RailPart> railParts)
    {
        var postCount = 0;

        foreach (ref readonly var part in railParts)
        {
            postCount += part.IsPost ? 1 : 0;
        }

        // Fragments stay in the world after their guardrail was restored, so they need their own room. Each one is
        // either a part of a guardrail or of a car.
        railBeams = new BoxInstance[railParts.Length - postCount + GameWorld.MaxFragmentCount];
        instances = new BoxInstance[
            objects.Boxes.Length + World.Props.Length +
            (Torches == null ? 0 : Torches.Count) + roadsideView.InstanceCapacity + postCount +
            GameWorld.MaxFragmentCount + SpikeStripCount + HideoutView.MaxCount +
            (StreetRaces == null ? 0 : StreetRaceMarkers.GetCapacity(StreetRaces)) + BossMarkerCount];
    }

    /// <returns>A flat box with warning stripes, because single nails would be too small to see.</returns>
    private static BoxInstance CreateSpikes(in SpikeStrip spikes, WorldPosition cameraPosition)
    {
        // The stripes follow each other along Z.
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2f);

        return new BoxInstance(
            spikes.Pose.Position - cameraPosition,
            spikes.Pose.Orientation * turn,
            new Vector3(SpikeStrip.HalfDepth, SpikeStripHeight, spikes.HalfLength),
            new Vector3(0.02f),
            new Vector3(0.5f, 0.35f, 0.02f),
            Emission: Vector3.Zero,
            Reflection: 4f);
    }

    private static BoxInstance CreateInstance(in Pose pose, Vector3 halfSize, Vector3 color, WorldPosition origin) =>
        new(pose.Position - origin, pose.Orientation, halfSize, color);
}
