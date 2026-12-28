using RacingGame;

#if DEBUG
Action<string>? onValidationMessage = Console.Error.WriteLine;
#else
Action<string>? onValidationMessage = null;
#endif

using var game = new Game(onValidationMessage);
game.Run();
