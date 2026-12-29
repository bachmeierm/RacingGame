using RacingGame.Simulation.Roadside;

namespace RacingGame.Simulation.Buildings;

/// <summary>Things that stand together on a sidewalk.</summary>
/// <param name="Length">The room along the street in meters.</param>
/// <param name="IsAtCurb">True beside the lanes, false in front of the houses.</param>
/// <param name="MinSidewalkWidth">Narrower sidewalks have no room for it, in meters.</param>
/// <param name="Parts">What belongs to it.</param>
internal sealed record PropGroup(
    float Length, bool IsAtCurb, float MinSidewalkWidth, params PropGroup.Part[] Parts)
{
    public static readonly PropGroup TrashCans = new(
        2f, IsAtCurb: false, 2f, new Part(RoadsideKind.TrashCan, -0.4f), new Part(RoadsideKind.TrashCan, 0.4f));

    public static readonly PropGroup TrashCan = new(1f, IsAtCurb: true, 2f, new Part(RoadsideKind.TrashCan));

    public static readonly PropGroup NewspaperBoxes = new(
        2f,
        IsAtCurb: false,
        2f,
        new Part(RoadsideKind.NewspaperBox, -0.55f),
        new Part(RoadsideKind.NewspaperBox),
        new Part(RoadsideKind.NewspaperBox, 0.55f));

    public static readonly PropGroup Bench = new(2.4f, IsAtCurb: false, 3f, new Part(RoadsideKind.Bench));
    public static readonly PropGroup Hydrant = new(1f, IsAtCurb: true, 2f, new Part(RoadsideKind.Hydrant));
    public static readonly PropGroup Sign = new(1f, IsAtCurb: true, 2f, new Part(RoadsideKind.StreetSign));

    public static readonly PropGroup Planter = new(1.2f, IsAtCurb: false, 2f, new Part(RoadsideKind.Planter));

    public static readonly PropGroup Barrels = new(
        2.4f,
        IsAtCurb: false,
        2f,
        new Part(RoadsideKind.Barrel, -0.75f),
        new Part(RoadsideKind.Barrel),
        new Part(RoadsideKind.Barrel, 0.75f));

    public static readonly PropGroup Stall = new(
        3.2f,
        IsAtCurb: false,
        2f,
        new Part(RoadsideKind.StallFrame),
        new Part(RoadsideKind.StallTable, Back: 0.1f));

    public static readonly PropGroup BusStop = new(
        6f,
        IsAtCurb: false,
        3f,
        new Part(RoadsideKind.ShelterFrame),
        new Part(RoadsideKind.ShelterWall, Back: 0.08f),
        new Part(RoadsideKind.Bench, Back: 0.25f),
        new Part(RoadsideKind.TrashCan, Along: 2.6f));

    /// <param name="Kind">What it is.</param>
    /// <param name="Along">The offset from the middle of the group along the street in meters.</param>
    /// <param name="Back">The distance to the edge at which the group stands in meters.</param>
    public readonly record struct Part(RoadsideKind Kind, float Along = 0f, float Back = 0f);
}
