namespace RacingGame.Effects;

internal enum ParticleKind
{
    /// <summary>A glowing piece of metal that leaves a short streak and cools down.</summary>
    Spark,

    /// <summary>A small dark piece of a car.</summary>
    Shard,

    /// <summary>A small, bright piece of a pane.</summary>
    Glass,

    /// <summary>A piece of torn wood.</summary>
    Splinter,

    /// <summary>A cloud that slows down, grows and dissolves.</summary>
    Dust,

    /// <summary>Like dust, but brighter, thinner and larger.</summary>
    Smoke,

    /// <summary>A dense, bright cloud that spreads quickly.</summary>
    TireSmoke,

    /// <summary>The dark cloud of a burning engine.</summary>
    WreckSmoke,

    /// <summary>A small piece of a plant that sinks slowly.</summary>
    Leaf
}
