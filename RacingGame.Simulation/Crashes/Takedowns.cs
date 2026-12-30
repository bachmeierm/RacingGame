using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Crashes;

/// <summary>Counts the cars that the player has wrecked, and knows which civilians they have pushed.</summary>
public sealed class Takedowns
{
    /// <summary>How long a takedown is worth a message, in seconds.</summary>
    private const float MessageTime = 2.5f;

    private readonly GameWorld world;
    private readonly Vehicle player;
    private readonly int firstCivilian;
    private readonly float[] timesSincePush;
    private float timeSinceLast = float.PositiveInfinity;

    /// <param name="world">The world with all cars.</param>
    /// <param name="player">The car of the player.</param>
    /// <param name="firstCivilian">The index of the first car of the traffic in the world.</param>
    /// <param name="civilianCount">The number of cars in the traffic.</param>
    public Takedowns(GameWorld world, Vehicle player, int firstCivilian, int civilianCount)
    {
        this.world = world;
        this.player = player;
        this.firstCivilian = firstCivilian;
        timesSincePush = new float[civilianCount];
        Array.Fill(timesSincePush, float.PositiveInfinity);
    }

    /// <summary>The number of takedowns so far.</summary>
    public int Count { get; private set; }

    /// <summary>The latest one. Only valid if there is one.</summary>
    public Takedown Last { get; private set; }

    /// <summary>Whether the latest one has just happened.</summary>
    public bool HasNew => timeSinceLast < MessageTime;

    /// <summary>Must be called after every step of the world, before the damage of the other cars is updated.</summary>
    public void Step()
    {
        timeSinceLast += PhysicsWorld.TimeStep;

        for (var i = 0; i < timesSincePush.Length; i++)
        {
            timesSincePush[i] = player.IsTouching(world.Vehicles[firstCivilian + i])
                ? 0f
                : timesSincePush[i] + PhysicsWorld.TimeStep;
        }
    }

    /// <param name="vehicle">The index in <see cref="GameWorld.Vehicles"/>.</param>
    /// <returns>True for the traffic, which cannot be taken down.</returns>
    public bool IsCivilian(int vehicle) => vehicle >= firstCivilian && vehicle < firstCivilian + timesSincePush.Length;

    internal void Add(TakedownKind kind, Vehicle victim)
    {
        Last = new Takedown(kind, victim);
        Count++;
        timeSinceLast = 0f;
        player.AddBoost(1f);
    }

    /// <returns>True if a car of the traffic touches the victim that the player has pushed within this time.</returns>
    internal bool IsHitByPushedTraffic(Vehicle victim, float maxTime)
    {
        for (var i = 0; i < timesSincePush.Length; i++)
        {
            if (timesSincePush[i] < maxTime && victim.IsTouching(world.Vehicles[firstCivilian + i]))
            {
                return true;
            }
        }

        return false;
    }
}
