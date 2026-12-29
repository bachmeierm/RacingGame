using System.Numerics;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Police;

/// <summary>
/// Hunts the player. Far away it follows the streets, close to a visible player it drives straight at them. Without a
/// trace, it looks around at random behind the place where the player was seen last.
/// </summary>
internal sealed class PursuitDriver : IWayChooser
{
    // Looking for the street of the player searches the whole city, so it does not happen in every step.
    private const int StepsPerSearch = 24;

    private const float LookAhead = 280f;
    private const float CornerCut = 10f;

    // Drives straight at the player within the first distance in meters and until the second one.
    private const float DirectDistance = 35f;
    private const float MaxDirectDistance = 50f;
    private const float MaxHeightDifference = 4f;

    // Closer than this in meters to where the player was seen last, there is nothing to find any more.
    private const float ReachedDistance = 25f;

    // Turning around has to save this distance in meters, and works below this speed in m/s.
    private const float MinTurnAroundGain = 60f;
    private const float TurnAroundSpeed = 4f;

    // The distance between the centers of the cars at which the pursuer stops, and the additional speed in m/s for each
    // meter that is left.
    private const float StopDistance = 5.5f;
    private const float ApproachGain = 0.8f;

    // Cars next to the player aim at a place this far to the side, and those in reserve stay back, in meters.
    private const float SideDistance = 2.6f;
    private const float ReserveDistance = 14f;

    // A car that drives ahead of the player passes them this far to the side, and decides for a side this far behind
    // them. Then it stays this far in front, and steers towards a place even further ahead, in meters.
    private const float PassingOffset = 2.6f;
    private const float SideChoiceDistance = 8f;
    private const float PassedDistance = 6f;
    private const float AheadDistance = 8f;
    private const float AheadAim = 15f;

    // How much faster it passes, and how much slower it is afterwards, in m/s.
    private const float PassingSpeed = 9f;
    private const float BlockingSpeed = 3f;

    // A player who is slower than this in m/s is not rammed but surrounded.
    private const float MinRamSpeed = 6f;

    // Pursuers steer away from each other within this distance in meters, and brake behind each other.
    private const float ColleagueDistance = 7f;
    private const float AvoidanceSteering = 0.5f;

    // The pursuer aims at where the player will be after this time in seconds at most.
    private const float MaxLeadTime = 0.6f;

    private const float SteeringGain = 2f;
    private const float PedalGain = 0.5f;

    // A slow car with the player further to the side than this in radians reverses.
    private const float ReverseAngle = 1.4f;
    private const float ReverseSpeed = 6f;

    // A car that is slower than this in m/s for this time in seconds is stuck and backs off for a while.
    private const float StuckSpeed = 1f;
    private const float StuckTime = 1f;
    private const float BackOffTime = 1.2f;

    private readonly RoadMap map;
    private readonly PoliceSettings settings;
    private readonly Random random;
    private readonly RouteDriver route;
    private MapPlace target;
    private int stepsToSearch;
    private bool isDirect;
    private bool isTurningAround;
    private bool hasReachedTarget;
    private float slowTime;
    private float backOffTime;

    /// <param name="map">The streets and the canyon.</param>
    /// <param name="vehicle">The car to drive.</param>
    /// <param name="settings">How the police drives.</param>
    /// <param name="random">Decides where to look for the player.</param>
    /// <param name="phase">See <see cref="RouteDriver"/>.</param>
    public PursuitDriver(RoadMap map, Vehicle vehicle, PoliceSettings settings, Random random, int phase)
    {
        this.map = map;
        this.settings = settings;
        this.random = random;
        route = new RouteDriver(
            map,
            vehicle,
            new RouteStyle(
                RouteStyle.MiddleOfRoad, CornerCut, LookAhead, settings.GripUse, float.PositiveInfinity),
            this,
            phase);
    }

    private Vehicle Vehicle => route.Vehicle;

    int IWayChooser.ChooseNext(int way)
    {
        if (!hasReachedTarget && map.GetNext(way, target.Way) is var next && next != RoadMap.None)
        {
            return next;
        }

        var ways = map.GetWaysAfter(way);
        var first = random.Next(ways.Length);

        for (var i = 0; i < ways.Length; i++)
        {
            var candidate = ways[(first + i) % ways.Length];

            if (candidate != RoadMap.GetOpposite(way) && map.IsStreet(candidate) && !map.IsDeadEnd(candidate))
            {
                return candidate;
            }
        }

        return RoadMap.None;
    }

    /// <summary>Starts to hunt from where the car is.</summary>
    public void Start(WorldPosition position, Vector3 velocity)
    {
        hasReachedTarget = false;
        target = map.Find(position, velocity);
        stepsToSearch = 0;
        isDirect = false;
        isTurningAround = false;
        slowTime = 0f;
        backOffTime = 0f;
        route.Restart();
    }

    /// <summary>Sets the input of the car for the next step.</summary>
    /// <param name="vehicles">All cars.</param>
    /// <param name="player">The car to hunt.</param>
    /// <param name="pursuit">What the police knows.</param>
    /// <param name="order">What to do.</param>
    public void Step(ReadOnlySpan<Vehicle> vehicles, Vehicle player, Pursuit pursuit, in PursuitOrder order)
    {
        var offset = player.Body.Pose.Position - Vehicle.Body.Pose.Position;
        var wasDirect = isDirect;
        isDirect = order.IsSeeing && MathF.Abs(offset.Y) < MaxHeightDifference &&
                   offset.Length() < (isDirect ? MaxDirectDistance : DirectDistance);

        if (isDirect)
        {
            DriveAt(vehicles, player, offset, order);
            return;
        }

        if (wasDirect)
        {
            Start(pursuit.LastKnownPosition, player.Body.LinearVelocity);
        }

        if (stepsToSearch-- == 0)
        {
            stepsToSearch = StepsPerSearch - 1;
            FindTarget(pursuit);
        }

        if (isTurningAround && Vehicle.Body.LinearVelocity.Length() < TurnAroundSpeed)
        {
            isTurningAround = false;
            route.Restart(map.GetOpposite(FindOwnPlace()));
        }

        route.Update(vehicles, isTurningAround ? 0f : settings.MaxSpeedKmh / 3.6f);
    }

    private void FindTarget(Pursuit pursuit)
    {
        var known = pursuit.LastKnownPosition;
        var hadReachedTarget = hasReachedTarget;
        var isNear = (known - Vehicle.Body.Pose.Position).Length() < ReachedDistance;
        hasReachedTarget = pursuit.State == PursuitState.Search && (hasReachedTarget || isNear);

        if (hasReachedTarget)
        {
            isTurningAround = false;

            if (!hadReachedTarget)
            {
                route.ChooseAgain();
            }

            return;
        }

        var previous = target;
        var own = FindOwnPlace();
        target = map.Find(known, Vector3.UnitX);
        var ahead = GetDistance(own, ref target);
        var otherTarget = target;
        var behind = GetDistance(map.GetOpposite(own), ref otherTarget);

        if (!route.IsInTurn && behind + MinTurnAroundGain < ahead)
        {
            target = otherTarget;
            isTurningAround = true;
            return;
        }

        isTurningAround = false;

        if (target.Way != previous.Way || hadReachedTarget)
        {
            route.ChooseAgain();
        }
    }

    /// <returns>
    /// The place of the car in the direction of its route. While it turns around, the car itself still faces the other
    /// direction.
    /// </returns>
    private MapPlace FindOwnPlace()
    {
        var place = route.FindPlace();
        return place.Way == RoadMap.GetOpposite(route.Way) ? map.GetOpposite(place) : place;
    }

    /// <param name="from">The start.</param>
    /// <param name="to">The place to reach in any direction. Receives the direction with the shorter route.</param>
    private float GetDistance(MapPlace from, ref MapPlace to)
    {
        var opposite = map.GetOpposite(to);
        var distance = map.GetDistance(from, to);
        var oppositeDistance = map.GetDistance(from, opposite);

        if (oppositeDistance < distance)
        {
            to = opposite;
        }

        return MathF.Min(distance, oppositeDistance);
    }

    private void DriveAt(ReadOnlySpan<Vehicle> vehicles, Vehicle player, Vector3 offset, in PursuitOrder order)
    {
        var body = Vehicle.Body;
        var distance = offset.Length();
        var speed = Vehicle.ForwardSpeed;

        // Nobody can slow down a player who stands. Waiting in front of them would only block the way for the others.
        var (aim, wanted) = order.Place == PursuitPlace.Ahead && player.Body.LinearVelocity.Length() > MinRamSpeed
            ? GetWayAhead(player, offset)
            : GetWayTo(player, offset, speed, order);
        wanted = MathF.Min(wanted, settings.MaxSpeedKmh / 3.6f);

        var local = Vector3.Transform(aim, Quaternion.Conjugate(body.Pose.Orientation));
        var angle = MathF.Atan2(local.X, -local.Z);

        // Whoever wants to stand is not stuck.
        var isStuck = body.LinearVelocity.Length() < StuckSpeed && wanted > StuckSpeed &&
                      distance > settings.CaughtDistance;
        slowTime = isStuck ? slowTime + PhysicsWorld.TimeStep : 0f;
        backOffTime = slowTime > StuckTime ? BackOffTime : backOffTime - PhysicsWorld.TimeStep;

        if (backOffTime > 0f ||
            (MathF.Abs(angle) > ReverseAngle && speed < ReverseSpeed && distance > settings.CaughtDistance))
        {
            // Backwards, the front turns away from the side to which the wheels point.
            Vehicle.Input = new VehicleInput(Throttle: 0f, Brake: 1f, Math.Clamp(-angle * SteeringGain, -1f, 1f));
            return;
        }

        if (wanted < StuckSpeed && MathF.Abs(speed) < StuckSpeed)
        {
            Vehicle.Input = new VehicleInput(Throttle: 0f, Brake: 0f, Steering: 0f, Handbrake: true);
            return;
        }

        var steering = angle * SteeringGain + GetAvoidance(vehicles, player, ref wanted);
        var pedals = (wanted - speed) * PedalGain;
        Vehicle.Input = new VehicleInput(
            Math.Clamp(pedals, 0f, 1f), Math.Clamp(-pedals, 0f, 1f), Math.Clamp(steering, -1f, 1f));
    }

    /// <returns>The place to steer at relative to the car, and the speed.</returns>
    private (Vector3 Aim, float Speed) GetWayTo(Vehicle player, Vector3 offset, float speed, in PursuitOrder order)
    {
        var distance = offset.Length();
        var velocity = player.Body.LinearVelocity;
        var aim = offset + velocity * MathF.Min(distance / MathF.Max(speed, 1f), MaxLeadTime);

        if (order.Place is PursuitPlace.Left or PursuitPlace.Right)
        {
            var side = order.Place == PursuitPlace.Left ? -SideDistance : SideDistance;
            aim += Vector3.Transform(Vector3.UnitX, player.Body.Pose.Orientation) * side;
        }

        var away = Vector3.Dot(velocity, offset / MathF.Max(distance, 1f));
        var rams = order.CanRam && order.Place != PursuitPlace.Reserve && velocity.Length() > MinRamSpeed;
        var gap = distance - (order.Place == PursuitPlace.Reserve ? ReserveDistance : rams ? 0f : StopDistance);

        return (aim, MathF.Max(away + gap * ApproachGain + (rams ? settings.RamSpeedKmh / 3.6f : 0f), 0f));
    }

    /// <returns>The same for a car that passes the player and then slows them down.</returns>
    private (Vector3 Aim, float Speed) GetWayAhead(Vehicle player, Vector3 offset)
    {
        var body = player.Body;
        var speed = body.LinearVelocity.Length();
        var direction = body.LinearVelocity / speed;
        var right = Vector3.Normalize(Vector3.Cross(direction, Vector3.UnitY));

        // Where the car is, seen from the player.
        var ahead = -Vector3.Dot(offset, direction);
        var across = -Vector3.Dot(offset, right);

        if (ahead > PassedDistance)
        {
            return (offset + direction * (ahead + AheadAim),
                MathF.Max(speed + (AheadDistance - ahead) * ApproachGain - BlockingSpeed, 0f));
        }

        var side = ahead > -SideChoiceDistance ? across : GetFreeSide(body.Pose.Position, direction, right);

        return (offset + direction * AheadAim + right * MathF.CopySign(PassingOffset, side), speed + PassingSpeed);
    }

    /// <returns>The side of the player with more street, positive for the right one.</returns>
    private float GetFreeSide(WorldPosition position, Vector3 direction, Vector3 right)
    {
        var place = map.Find(position, direction);

        return Vector3.Dot(map.Ways[place.Way].GetSample(place.Sample).Center - position, right);
    }

    /// <summary>Keeps the car away from everybody except the player.</summary>
    /// <param name="vehicles">All cars.</param>
    /// <param name="player">The car to hunt.</param>
    /// <param name="speed">The wanted speed, which falls behind a slower car.</param>
    /// <returns>The additional steering.</returns>
    private float GetAvoidance(ReadOnlySpan<Vehicle> vehicles, Vehicle player, ref float speed)
    {
        var body = Vehicle.Body;
        var toLocal = Quaternion.Conjugate(body.Pose.Orientation);
        var steering = 0f;

        foreach (var other in vehicles)
        {
            var offset = other.Body.Pose.Position - body.Pose.Position;

            if (other == Vehicle || other == player || !other.IsActive || offset.Length() > ColleagueDistance)
            {
                continue;
            }

            var local = Vector3.Transform(offset, toLocal);

            // Whoever is behind has to look out.
            if (local.Z > 0f)
            {
                continue;
            }

            var closeness = 1f - offset.Length() / ColleagueDistance;
            steering -= MathF.CopySign(AvoidanceSteering * closeness, local.X);

            if (MathF.Abs(local.X) < Vehicle.Settings.BodyWidth)
            {
                speed = MathF.Min(speed, MathF.Max(other.ForwardSpeed, 0f));
            }
        }

        return steering;
    }
}
