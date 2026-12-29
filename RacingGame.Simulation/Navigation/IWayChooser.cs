namespace RacingGame.Simulation.Navigation;

/// <summary>Decides where a car drives at a junction.</summary>
public interface IWayChooser
{
    /// <param name="way">The index of the way that leads to the junction.</param>
    /// <returns>The way behind the junction, or <see cref="RoadMap.None"/> to stop in front of it.</returns>
    int ChooseNext(int way);
}
