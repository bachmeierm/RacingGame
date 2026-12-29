using System.Numerics;
using ImGuiNET;
using NUnit.Framework;
using RacingGame.Hud;

namespace RacingGame.Tests.Game;

/// <summary>Provides a canvas for displays without a window.</summary>
public abstract class HudFixture
{
    private protected const float DeltaTime = 1f / 60f;

    private protected static readonly Vector2 WindowSize = new(2560f, 1440f);

    private protected HudCanvas Canvas { get; private set; } = null!;

    [SetUp]
    public void CreateCanvas()
    {
        ImGui.CreateContext();
        var io = ImGui.GetIO();
        io.DisplaySize = WindowSize;
        io.DeltaTime = DeltaTime;
        io.Fonts.AddFontDefault();
        Canvas = new HudCanvas(io.Fonts, WindowSize.Y);
        io.Fonts.GetTexDataAsRGBA32(out IntPtr _, out _, out _);
    }

    [TearDown]
    public void DestroyContext()
    {
        ImGui.DestroyContext();
    }

    private protected void Begin()
    {
        ImGui.NewFrame();
        Canvas.Begin(WindowSize, DeltaTime);
    }
}
