namespace RacingGame.Simulation.Physics;

/// <summary>
/// Visits the triangles of a surface near a box. Only used as a type constraint, so calls are direct.
/// </summary>
internal interface ITriangleQuery
{
    /// <param name="triangle">The next triangle relative to the center of the box.</param>
    /// <returns>False if there are no more triangles.</returns>
    bool TryGetNext(out Triangle triangle);
}
