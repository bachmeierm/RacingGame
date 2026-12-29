using System.Numerics;

namespace RacingGame.Rendering;

/// <summary>A corner of a mesh, no matter how its surface looks.</summary>
public interface IMeshVertex
{
    Vector3 Position { get; }
}
