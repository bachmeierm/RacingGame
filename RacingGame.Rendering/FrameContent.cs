using ImGuiNET;
using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>Everything that the passes of a frame draw.</summary>
internal readonly ref struct FrameContent
{
    public required FrameData<ViewConstants> View { get; init; }

    public required SceneContent Scene { get; init; }

    public required PostProcessing PostProcessing { get; init; }

    public required ImDrawDataPtr UserInterface { get; init; }
}
