using System.Numerics;

namespace RacingGame.Rendering;

/// <summary>Everything that is visible in the world during one frame.</summary>
public readonly ref struct SceneContent
{
    /// <summary>The point of view.</summary>
    public required CameraView Camera { get; init; }

    /// <summary>The time in seconds since the start of the game, which moves the fog.</summary>
    public required double Time { get; init; }

    public required ReadOnlySpan<BoxInstance> Boxes { get; init; }

    /// <summary>The beams of the breakable guardrails. X points towards the road.</summary>
    public required ReadOnlySpan<BoxInstance> RailBeams { get; init; }

    /// <summary>The bodies and wheels of the cars. Those with the same shape should follow each other.</summary>
    public required ReadOnlySpan<CarInstance> Cars { get; init; }

    public required ReadOnlySpan<MeshInstance> Meshes { get; init; }

    /// <summary>The meshes of the streets, which have their own numbers.</summary>
    public required ReadOnlySpan<MeshInstance> Streets { get; init; }

    /// <summary>The meshes of the buildings, which have their own numbers too.</summary>
    public required ReadOnlySpan<MeshInstance> Buildings { get; init; }

    /// <summary>The plants and rocks. Batches with the same shape should follow each other.</summary>
    public required ReadOnlySpan<NatureBatch> Nature { get; init; }

    /// <summary>The marks of tires on the ground.</summary>
    public required ReadOnlySpan<SkidMarkInstance> SkidMarks { get; init; }

    /// <summary>The particles in the order of drawing, those that hide others last.</summary>
    public required ReadOnlySpan<ParticleInstance> Particles { get; init; }

    /// <summary>Particles that are drawn after all others, because they shine through them.</summary>
    public required ReadOnlySpan<ParticleInstance> Flames { get; init; }

    /// <summary>
    /// The lamps that move. Each one costs time in every pixel, so there should only be a few. The first one throws
    /// shadows.
    /// </summary>
    public required ReadOnlySpan<SpotLight> Lights { get; init; }

    /// <summary>The origin of the lamps of <see cref="Renderer.SetLamps"/> relative to the camera.</summary>
    public required Vector3 LampOrigin { get; init; }

    /// <summary>
    /// The surface of the wet street around the camera, relative to the camera. Null if there is none.
    /// </summary>
    public required Plane? WetGround { get; init; }

    /// <summary>
    /// One bit for each lamp of <see cref="Renderer.SetLamps"/> that is off. May be shorter, the others are on.
    /// </summary>
    public required ReadOnlySpan<uint> BrokenLamps { get; init; }
}
