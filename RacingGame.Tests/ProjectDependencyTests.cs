using System.Reflection;
using NUnit.Framework;

namespace RacingGame.Tests;

/// <summary>Guards the project dependencies defined in docs/ARCHITECTURE.md.</summary>
public sealed class ProjectDependencyTests
{
    [TestCase("RacingGame.Simulation")]
    [TestCase("RacingGame.Audio", "Silk.NET.OpenAL", "Silk.NET.Core")]
    [TestCase("RacingGame.RHI")]
    [TestCase("RacingGame.Rendering", "RacingGame.RHI", "ImGui.NET")]
    public void AssemblyUsesOnlyAllowedDependencies(string assemblyName, params string[] allowedDependencies)
    {
        var dependencies = Assembly.Load(assemblyName)
            .GetReferencedAssemblies()
            .Select(reference => reference.Name!)
            .Where(name => !IsFrameworkAssembly(name));

        Assert.That(dependencies, Is.SubsetOf(allowedDependencies));
    }

    private static bool IsFrameworkAssembly(string name) =>
        name.StartsWith("System.", StringComparison.Ordinal);
}
