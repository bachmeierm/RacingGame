namespace RacingGame.Simulation.Roads;

/// <summary>What stands at the side of a road.</summary>
public enum RoadBarrier
{
    None,

    /// <summary>Withstands every impact.</summary>
    Guardrail,

    /// <summary>Black and yellow. A hard impact breaks the pieces that were hit.</summary>
    BreakableGuardrail,

    /// <summary>A rock face that rises directly at the side of the road.</summary>
    Rock
}
