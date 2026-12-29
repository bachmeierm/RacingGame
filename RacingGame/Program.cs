using RacingGame;

#if DEBUG
Action<string>? onValidationMessage = Console.Error.WriteLine;
#else
Action<string>? onValidationMessage = null;
#endif

Track track;

switch (args)
{
    case []:
        track = Track.CreateCanyon();
        break;

    case ["--city"]:
        track = Track.CreateCanyon() with { StartsInCity = true };
        break;

    case ["--test-track"]:
        track = Track.CreateTestTrack();
        break;

    default:
        Console.Error.WriteLine("Usage: RacingGame [--city | --test-track]");
        return 1;
}

using var game = new Game(track, onValidationMessage);
game.Run();

return 0;
