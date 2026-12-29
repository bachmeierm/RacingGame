namespace RacingGame.Simulation.Nature;

public enum NatureKind
{
    Pine,

    /// <summary>A tree without leaves.</summary>
    DeadTree,

    /// <summary>Vehicles drive through it.</summary>
    Bush,

    /// <summary>Solid if it is large.</summary>
    Rock,

    /// <summary>A slender trunk with a crown of fronds.</summary>
    Palm,

    /// <summary>A large tree with a round crown.</summary>
    Oak,

    /// <summary>A small tree on a sidewalk.</summary>
    StreetTree,

    /// <summary>A piece of a hedge along its X axis. Vehicles drive through it.</summary>
    Hedge,

    /// <summary>Leaves that grow up a wall. The wall is behind it at Z = 0.</summary>
    Ivy
}
