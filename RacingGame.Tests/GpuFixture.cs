using System.Collections.Concurrent;
using NUnit.Framework;
using RacingGame.RHI.Vulkan;
using Silk.NET.Maths;
using Silk.NET.Windowing;

namespace RacingGame.Tests;

/// <summary>Provides the real GPU and a hidden window. Every validation message fails the test.</summary>
public abstract class GpuFixture
{
    private readonly ConcurrentQueue<string> validationMessages = new();

    protected IWindow Window { get; private set; } = null!;

    protected VulkanDevice Device { get; private set; } = null!;

    /// <summary>Validation distorts measurements, so performance tests turn it off.</summary>
    protected virtual bool UseValidation => true;

    [SetUp]
    public void CreateDevice()
    {
        validationMessages.Clear();

        Window = Silk.NET.Windowing.Window.Create(WindowOptions.DefaultVulkan with
        {
            Size = new Vector2D<int>(320, 180),
            IsVisible = false
        });
        Window.Initialize();

        Device = new VulkanDevice(
            Window.VkSurface!, UseValidation ? validationMessages.Enqueue : null, validateShaders: UseValidation);
    }

    [TearDown]
    public void DestroyDevice()
    {
        Device.Dispose();
        Window.Dispose();

        Assert.That(validationMessages, Is.Empty);
    }
}
