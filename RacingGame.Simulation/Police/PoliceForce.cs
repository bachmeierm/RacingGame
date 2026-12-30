using System.Numerics;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Traffic;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Police;

/// <summary>
/// All police cars. One of them is on patrol. When it sees the player offend, it starts a pursuit, and more cars join
/// with every heat level.
/// </summary>
public sealed class PoliceForce
{
    // How long the end of a pursuit and a wreck are worth a message, in seconds.
    private const float ResultTime = 3f;

    private const int SuvCount = 2;

    // Looking for walls takes time, and nobody reacts faster. The cars take turns.
    private const int StepsPerLook = 24;
    private const int TriesPerLook = 60;

    // The centers of two cars that touch each other are closer than this in meters.
    private const float TouchDistance = 6f;

    private readonly GameWorld world;
    private readonly Vehicle player;
    private readonly PoliceSettings settings;
    private readonly HiddenPlaces places;
    private readonly PoliceCar[] cars;
    private readonly PoliceCar[] hunters;
    private PoliceCar? boxer;
    private int step;
    private int stepsSinceRam = StepsPerLook;
    private Vector3 previousPlayerVelocity;
    private float timeSinceResult = float.PositiveInfinity;
    private float timeSinceWreck = float.PositiveInfinity;
    private float timeSinceRoadBlock = float.PositiveInfinity;

    /// <param name="map">The streets and the canyon.</param>
    /// <param name="world">The world with all cars.</param>
    /// <param name="player">The car to watch.</param>
    /// <param name="firstVehicle">The index of the first of <see cref="CreateVehicles"/>. The others follow.</param>
    /// <param name="traffic">The traffic in which the police cars drive.</param>
    /// <param name="trafficSettings">How they drive on patrol.</param>
    /// <param name="settings">How they hunt.</param>
    /// <param name="seed">The same number gives the same police.</param>
    public PoliceForce(
        RoadMap map,
        GameWorld world,
        Vehicle player,
        int firstVehicle,
        CityTraffic traffic,
        TrafficSettings trafficSettings,
        PoliceSettings settings,
        int seed)
    {
        this.world = world;
        this.player = player;
        this.settings = settings;
        var random = new Random(seed);
        places = new HiddenPlaces(map, world, random);
        Pursuit = new Pursuit(settings);
        Heat = new Heat(settings);
        cars = new PoliceCar[GetCarCount(settings)];

        for (var i = 0; i < cars.Length; i++)
        {
            var vehicle = world.Vehicles[firstVehicle + i];
            cars[i] = new PoliceCar(
                world,
                player,
                settings,
                new Civilian(trafficSettings.CarCount + i, vehicle, map, traffic.Claims, trafficSettings, random),
                new PursuitDriver(map, vehicle, settings, random, phase: i),
                IsSuv(i, settings));
        }

        hunters = cars[..^RoadBlock.MaxCars];
        RoadBlock = new RoadBlock(map, world, player, settings, cars[^RoadBlock.MaxCars..], random);
    }

    public Pursuit Pursuit { get; }

    public Heat Heat { get; }

    /// <summary>All cars, no matter whether they hunt or block a road.</summary>
    public ReadOnlySpan<PoliceCar> Cars => cars;

    public RoadBlock RoadBlock { get; }

    /// <summary>Where the player escapes sooner.</summary>
    public HidingPlace[] HidingPlaces { get; init; } = [];

    /// <summary>What the player can let fall onto police cars, or null if there is nothing.</summary>
    public PursuitBreakers? Breakers { get; init; }

    /// <summary>Whether the player has driven over nails. The tires are repaired after the pursuit.</summary>
    public bool HasFlatTires { get; private set; }

    /// <summary>How the last pursuit ended.</summary>
    public PursuitEvent LastResult { get; private set; }

    /// <summary>Whether a pursuit has just ended with a result.</summary>
    public bool HasNewResult => timeSinceResult < ResultTime;

    /// <summary>The number of police cars that were wrecked in pursuits so far.</summary>
    public int WreckCount { get; private set; }

    /// <summary>Whether a police car has just been wrecked.</summary>
    public bool HasNewWreck => timeSinceWreck < ResultTime;

    /// <summary>Whether the radio has just announced a road block.</summary>
    public bool HasNewRoadBlock => timeSinceRoadBlock < ResultTime;

    /// <returns>The number of vehicles that the police needs.</returns>
    public static int GetCarCount(PoliceSettings settings) => settings.MaxCars + SuvCount + RoadBlock.MaxCars;

    /// <param name="car">How normal cars drive.</param>
    /// <param name="settings">The number of cars, and how heavy SUVs are.</param>
    /// <param name="pose">Where the cars wait outside of the world.</param>
    /// <returns>The vehicles that the police needs, in the right order.</returns>
    public static VehicleStart[] CreateVehicles(VehicleSettings car, PoliceSettings settings, in Pose pose)
    {
        // Stronger springs carry the additional mass as before.
        var suv = car with
        {
            Mass = car.Mass * settings.SuvMass,
            SpringStiffness = car.SpringStiffness * settings.SuvMass,
            SpringDamping = car.SpringDamping * settings.SuvMass
        };
        var result = new VehicleStart[GetCarCount(settings)];

        for (var i = 0; i < result.Length; i++)
        {
            result[i] = new VehicleStart(IsSuv(i, settings) ? suv : car, pose, Vector3.Zero);
        }

        return result;
    }

    /// <summary>Lets the police act. Must be called before the step of the world.</summary>
    /// <param name="isOnDuty">False while the police ignores the player.</param>
    public PursuitEvent Step(bool isOnDuty)
    {
        timeSinceResult += PhysicsWorld.TimeStep;
        stepsSinceRam = IsRamming() ? 0 : stepsSinceRam + 1;
        previousPlayerVelocity = player.Body.LinearVelocity;
        step = (step + 1) % StepsPerLook;
        TakeDamage();

        for (var i = 0; i < hunters.Length; i++)
        {
            if (step == i * StepsPerLook / hunters.Length)
            {
                hunters[i].Look(isOnDuty);
                Deploy(hunters[i], isOnDuty);
            }
        }

        UpdateRoadBlock();

        if (!isOnDuty && Pursuit.State != PursuitState.None)
        {
            EndPursuit();
        }

        var result = isOnDuty ? Pursuit.Step(Observe()) : PursuitEvent.None;

        if (result == PursuitEvent.Started)
        {
            Heat.Reset();
            timeSinceRoadBlock = float.PositiveInfinity;

            foreach (var car in hunters)
            {
                if (IsReady(car))
                {
                    car.StartHunting(Pursuit);
                }
            }
        }
        else if (result != PursuitEvent.None)
        {
            LastResult = result;
            timeSinceResult = 0f;
            StopHunting();
        }

        if (Pursuit.State != PursuitState.None)
        {
            Heat.Step(Pursuit.State);
        }

        UpdateTires();
        ChooseBoxer();

        foreach (var car in cars)
        {
            if (car.Vehicle.IsActive)
            {
                car.Step(Pursuit, GetPlace(car), Heat.CanRam);
            }
        }

        return result;
    }

    /// <summary>Lets the player go without a result.</summary>
    public void EndPursuit()
    {
        Pursuit.End();
        StopHunting();
    }

    /// <returns>How many cars with flashing beacons are closer to the player.</returns>
    public int GetAlarmRank(PoliceCar car)
    {
        var distance = car.DistanceToPlayer;
        var rank = 0;

        foreach (var other in cars)
        {
            rank += other != car && other.AlarmTime > 0f && other.DistanceToPlayer < distance ? 1 : 0;
        }

        return rank;
    }

    /// <returns>How many hunting cars are closer to the player.</returns>
    private int GetRank(PoliceCar car)
    {
        var distance = car.DistanceToPlayer;
        var rank = 0;

        foreach (var other in hunters)
        {
            rank += other != car && other != boxer && other.IsHunting && other.DistanceToPlayer < distance ? 1 : 0;
        }

        return rank;
    }

    private static bool IsReady(PoliceCar car) => car.Vehicle.IsActive && !car.IsWrecked;

    private void TakeDamage()
    {
        timeSinceWreck += PhysicsWorld.TimeStep;
        var isPlayerTouching = player.TryGetHardestContact(out _);

        foreach (var car in cars)
        {
            if (!car.Vehicle.IsActive)
            {
                continue;
            }

            var isTouched = isPlayerTouching && car.DistanceToPlayer < TouchDistance &&
                            car.Vehicle.TryGetHardestContact(out _);

            var isBuried = Breakers != null && Breakers.Hits(car.Vehicle.Body.Pose.Position);

            if (!car.TakeDamage(isTouched, isBuried))
            {
                continue;
            }

            timeSinceWreck = 0f;
            world.BreakPartsOff(car.Vehicle);

            if (Pursuit.State != PursuitState.None)
            {
                Heat.AddWreck();
                WreckCount++;
            }
        }
    }

    private void UpdateRoadBlock()
    {
        timeSinceRoadBlock += PhysicsWorld.TimeStep;
        RoadBlock.Step();

        // In between the looks of two cars.
        if (step != 1)
        {
            return;
        }

        RoadBlock.TryVanish(Pursuit.State != PursuitState.None);

        if (Pursuit.State == PursuitState.Chase && Heat.HasRoadBlocks &&
            timeSinceRoadBlock > settings.RoadBlockInterval && RoadBlock.TryAppear(Heat.HasSpikes))
        {
            timeSinceRoadBlock = 0f;
        }
    }

    private void UpdateTires()
    {
        var isPursuit = Pursuit.State != PursuitState.None;

        if (isPursuit && !HasFlatTires && RoadBlock.Spikes is { } spikes && spikes.IsTouchedBy(player))
        {
            HasFlatTires = true;
            player.TireGrip = settings.FlatTireGrip;
            player.TireResistance = settings.FlatTireResistance;
        }
        else if (!isPursuit && HasFlatTires)
        {
            HasFlatTires = false;
            player.TireGrip = 1f;
            player.TireResistance = 0f;
        }
    }

    private void StopHunting()
    {
        foreach (var car in hunters)
        {
            if (car.IsHunting)
            {
                car.StopHunting();
            }
        }
    }

    private PoliceObservation Observe()
    {
        var body = player.Body;
        var speed = body.LinearVelocity.Length();
        var isSeen = false;
        var distance = float.PositiveInfinity;

        foreach (var car in hunters)
        {
            if (IsReady(car))
            {
                isSeen |= car.IsSeeing;
                distance = MathF.Min(distance, car.DistanceToPlayer);
            }
        }

        // A ram counts until everybody has looked.
        return new PoliceObservation(
            isSeen,
            stepsSinceRam < StepsPerLook || speed > settings.SpeedingKmh / 3.6f,
            distance,
            speed,
            body.Pose.Position,
            IsInHidingPlace(body.Pose.Position));
    }

    private bool IsInHidingPlace(WorldPosition position)
    {
        foreach (var place in HidingPlaces)
        {
            if (place.Contains(position))
            {
                return true;
            }
        }

        return false;
    }

    /// <returns>True for the cars between the normal ones and those of the road block.</returns>
    private static bool IsSuv(int index, PoliceSettings settings) =>
        index >= settings.MaxCars && index < settings.MaxCars + SuvCount;

    /// <returns>The closest cars surround the player, the others stay behind them.</returns>
    private PursuitPlace GetPlace(PoliceCar car) =>
        car == boxer ? PursuitPlace.Ahead : (PursuitPlace)Math.Min(GetRank(car), (int)PursuitPlace.Reserve);

    /// <summary>
    /// Sends one car in front of the player as long as another one stays behind. The same car keeps the job while it
    /// sees the player, because overtaking takes time.
    /// </summary>
    private void ChooseBoxer()
    {
        if (!Heat.CanBox || Pursuit.State != PursuitState.Chase)
        {
            boxer = null;
            return;
        }

        if (boxer is { IsHunting: true, IsSeeing: true })
        {
            return;
        }

        boxer = null;
        var count = 0;

        foreach (var car in hunters)
        {
            if (!car.IsHunting)
            {
                continue;
            }

            count++;

            if (car.IsSeeing && (boxer == null || IsBetterBoxer(car, boxer)))
            {
                boxer = car;
            }
        }

        if (count < 2)
        {
            boxer = null;
        }
    }

    private static bool IsBetterBoxer(PoliceCar car, PoliceCar other) =>
        car.IsSuv == other.IsSuv ? car.DistanceToPlayer < other.DistanceToPlayer : car.IsSuv;

    /// <summary>Lets a car appear where it is needed, or vanish where it is not, always out of sight.</summary>
    private void Deploy(PoliceCar car, bool isOnDuty)
    {
        var position = player.Body.Pose.Position;
        var isPursuit = Pursuit.State != PursuitState.None;

        if (!car.Vehicle.IsActive)
        {
            // Nobody joins a search, because a car from nowhere would find the player by chance.
            var neededCount = !isPursuit ? 1 : Pursuit.State == PursuitState.Chase ? Heat.CarCount : 0;
            var distances = (settings.MinDistance, settings.MaxDistance);

            if (isOnDuty && GetReadyCount() < neededCount && car.IsSuv == NeedsSuv(isPursuit) &&
                places.TryFind(car.Driver, position, distances, TriesPerLook, canBeSeen: false, out var place))
            {
                car.Appear(place);

                if (isPursuit)
                {
                    car.StartHunting(Pursuit);
                }
            }

            return;
        }

        var isUseless = car.IsWrecked
            ? car.DistanceToPlayer > settings.MinDistance
            : !isPursuit &&
              (car.IsStranded || car.IsSuv || car.DistanceToPlayer > settings.MaxDistance || GetReadyCount() > 1);

        if (isUseless && !Visibility.CanSee(world, position, car.Vehicle.Body.Pose.Position))
        {
            car.Vanish();
        }
    }

    /// <returns>Whether the next car is an SUV. At the last level, they come first.</returns>
    private bool NeedsSuv(bool isPursuit)
    {
        if (!isPursuit || !Heat.HasSuvs)
        {
            return false;
        }

        foreach (var car in hunters)
        {
            if (car.IsSuv && !car.Vehicle.IsActive)
            {
                return true;
            }
        }

        return false;
    }

    private int GetReadyCount()
    {
        var count = 0;

        foreach (var car in hunters)
        {
            count += IsReady(car) ? 1 : 0;
        }

        return count;
    }

    /// <returns>
    /// True if the player has driven hard into another car in the last step. Being hit by somebody does not count.
    /// </returns>
    private bool IsRamming()
    {
        if (!IsHit(player))
        {
            return false;
        }

        foreach (var vehicle in world.Vehicles)
        {
            var offset = vehicle.Body.Pose.Position - player.Body.Pose.Position;

            var distance = offset.Length();
            var isApproaching = Vector3.Dot(previousPlayerVelocity, offset) > settings.RammingKmh / 3.6f * distance;

            if (vehicle != player && vehicle.IsActive && distance < TouchDistance && isApproaching && IsHit(vehicle))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsHit(Vehicle vehicle) =>
        vehicle.TryGetHardestContact(out var contact) &&
        contact.Impulse / vehicle.Settings.Mass > settings.RammingKmh / 3.6f;
}
