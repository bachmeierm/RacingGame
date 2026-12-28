# Nightshift (working title)

Arcade open world racing game set in a coastal city at night. C# on Vulkan.

## Building
Requires Windows, a GPU with Vulkan 1.3 and the [.NET 10 SDK](https://dotnet.microsoft.com/download). Debug builds and
the tests also need the validation layer from the [Vulkan SDK](https://vulkan.lunarg.com/).

```
dotnet build
dotnet test
dotnet run --project RacingGame
```

## Documents
- [Game design](GAME_DESIGN.md)
- [Architecture](docs/ARCHITECTURE.md)
- [RHI](docs/RHI.md)
- [Milestone 1](docs/milestones/M1-testfahrt.md)
- [Guidelines for contributors and agents](AGENTS.md)
