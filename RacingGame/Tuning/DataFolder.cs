namespace RacingGame.Tuning;

internal static class DataFolder
{
    private const string FolderName = "Data";
    private const string SolutionFileName = "RacingGame.slnx";

    private static readonly string Root = FindRoot();

    public static string GetPath(string fileName) => Path.Combine(Root, fileName);

    /// <summary>
    /// During development this is the folder in the repository, so saved values can be committed. An installed game uses
    /// the copy next to the program.
    /// </summary>
    private static string FindRoot()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder != null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, SolutionFileName)))
            {
                return Path.Combine(folder.FullName, FolderName);
            }
        }

        return Path.Combine(AppContext.BaseDirectory, FolderName);
    }
}
