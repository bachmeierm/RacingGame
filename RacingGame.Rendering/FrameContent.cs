using ImGuiNET;
using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>Everything that the passes of a frame draw.</summary>
internal readonly ref struct FrameContent
{
    /// <summary>What the camera sees.</summary>
    public required GpuView View { get; init; }

    /// <summary>What wet streets reflect, or null if nothing has to be drawn.</summary>
    public required GpuView? MirrorView { get; init; }

    /// <summary>The boxes of the scene, already uploaded.</summary>
    public required FrameData<BoxInstance> Boxes { get; init; }

    /// <summary>The beams of the breakable guardrails, already uploaded.</summary>
    public required FrameData<BoxInstance> RailBeams { get; init; }

    /// <summary>The bodies and wheels of the cars, already uploaded.</summary>
    public required FrameData<CarInstance> Cars { get; init; }

    public required SceneContent Scene { get; init; }

    public required PostProcessing PostProcessing { get; init; }

    public required ImDrawDataPtr UserInterface { get; init; }
}
