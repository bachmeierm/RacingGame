using RacingGame;

const string validateShadersOption = "--validate-shaders";

#if DEBUG
Action<string>? onValidationMessage = Console.Error.WriteLine;
#else
Action<string>? onValidationMessage = null;
#endif

Track track;

switch (args.Where(argument => argument != validateShadersOption).ToArray())
{
    case []:
        track = Track.CreateCanyon() with { StartsInCity = true };
        break;

    case ["--canyon"]:
        track = Track.CreateCanyon();
        break;

    case ["--prototype"]:
        track = Track.CreatePrototype();
        break;

    case ["--test-track"]:
        track = Track.CreateTestTrack();
        break;

    default:
        Console.Error.WriteLine("Usage: RacingGame [--canyon | --prototype | --test-track] [--validate-shaders]");
        return 1;
}

using var game = new Game(track, onValidationMessage, args.Contains(validateShadersOption));
game.Run();

return 0;
