# Nightshift (working title)

Arcade open world racing game set in a coastal city at night. C# on Vulkan.

## Building
Requires Windows, a GPU with Vulkan 1.3, the [.NET 10 SDK](https://dotnet.microsoft.com/download) and the
[Vulkan SDK](https://vulkan.lunarg.com/). The Vulkan SDK provides the shader compiler and the validation layer.

```
dotnet build
dotnet test
dotnet run --project RacingGame
```

The game starts at the hideout in the quarter. `dotnet run --project RacingGame -- --canyon` starts at the top of the
canyon for a duel without Mara. `--test-track` opens the test track with ramps and pylons instead.

Performance tests only run on request:
```
dotnet test -c Release --filter "FullyQualifiedName~DrawPerformance"
```

The same applies to the test that lets traffic and police drive for an hour of game time:
```
dotnet test -c Release --filter "FullyQualifiedName~NobodyIsStuckForever"
```

## Documents
- [Game design](GAME_DESIGN.md)
- [Architecture](docs/ARCHITECTURE.md)
- [RHI](docs/RHI.md)
- [Milestone 1](docs/milestones/M1-testfahrt.md)
- [Milestone 2](docs/milestones/M2-canyon-duell.md)
- [Guidelines for contributors and agents](AGENTS.md)
