using RacingGame.Simulation.Vehicles;

namespace RacingGame.Hud;

/// <summary>What the parts are called and what they do.</summary>
internal static class TuningNames
{
    public static string Get(TuningPart part) => part switch
    {
        TuningPart.Engine => "MOTOR",
        TuningPart.Turbo => "TURBO",
        TuningPart.Gearbox => "GETRIEBE",
        TuningPart.Tires => "REIFEN",
        TuningPart.Brakes => "BREMSEN",
        TuningPart.Suspension => "FAHRWERK",
        TuningPart.Boost => "BOOST",
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, message: null)
    };

    public static string GetEffect(TuningPart part) => part switch
    {
        TuningPart.Engine => "MEHR SCHUB, HÖHERES TEMPO",
        TuningPart.Turbo => "MEHR SCHUB AB 100 KM/H",
        TuningPart.Gearbox => "MEHR ANTRITT, SCHNELLER SCHALTEN",
        TuningPart.Tires => "MEHR GRIP IN DER KURVE",
        TuningPart.Brakes => "KÜRZERER BREMSWEG",
        TuningPart.Suspension => "DIREKTER LENKEN, WENIGER WANKEN",
        TuningPart.Boost => "MEHR KRAFT, LÄNGERE DAUER",
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, message: null)
    };
}
