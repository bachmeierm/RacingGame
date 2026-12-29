namespace RacingGame.Simulation.Physics;

/// <summary>What covers a cell of a <see cref="HeightField"/>.</summary>
public enum GroundKind : byte
{
    /// <summary>Loose earth and rock.</summary>
    Wild,

    /// <summary>A lawn, which is loose too.</summary>
    Lawn,

    /// <summary>Firm slabs or concrete.</summary>
    Paved
}
