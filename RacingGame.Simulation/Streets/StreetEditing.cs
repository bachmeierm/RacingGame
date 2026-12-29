namespace RacingGame.Simulation.Streets;

/// <summary>Changes a street plan. Every method returns a new one.</summary>
public static class StreetEditing
{
    public static StreetPlan SetJunction(StreetPlan plan, int junction, StreetPoint point) =>
        plan with { Junctions = Replace(plan.Junctions, junction, point) };

    public static StreetPlan SetStreet(StreetPlan plan, int street, StreetLine line) =>
        plan with { Streets = Replace(plan.Streets, street, line) };

    /// <summary>Renames a street together with all that share its name.</summary>
    public static StreetPlan Rename(StreetPlan plan, int street, string name)
    {
        var oldName = plan.Streets[street].Name;

        // Streets without a name do not belong together.
        return oldName.Length == 0
            ? SetStreet(plan, street, plan.Streets[street] with { Name = name })
            : plan with
            {
                Streets = [.. plan.Streets.Select(line => line.Name == oldName ? line with { Name = name } : line)]
            };
    }

    public static StreetPlan SetBend(StreetPlan plan, int street, int bend, StreetPoint point)
    {
        var line = plan.Streets[street];
        return SetStreet(plan, street, line with { Points = Replace(line.Points, bend, point) });
    }

    /// <summary>Adds a junction, which becomes the last one, and a street to it.</summary>
    /// <param name="plan">The old plan.</param>
    /// <param name="start">Where the new street starts.</param>
    /// <param name="end">The new junction.</param>
    /// <param name="style">The new street gets the widths of this one.</param>
    public static StreetPlan Extend(StreetPlan plan, int start, StreetPoint end, StreetLine style) =>
        Connect(plan with { Junctions = [.. plan.Junctions, end] }, start, plan.Junctions.Length, style);

    /// <summary>Adds a straight street, which becomes the last one.</summary>
    /// <param name="plan">The old plan.</param>
    /// <param name="start">The first junction.</param>
    /// <param name="end">The second junction.</param>
    /// <param name="style">The new street gets the widths of this one.</param>
    public static StreetPlan Connect(StreetPlan plan, int start, int end, StreetLine style) =>
        plan with { Streets = [.. plan.Streets, style with { Start = start, End = end, Points = [] }] };

    /// <param name="plan">The old plan.</param>
    /// <param name="street">The street that gets another bend.</param>
    /// <param name="bend">The index of the new bend.</param>
    /// <param name="point">Where it is. Everything else is copied from its neighbor.</param>
    public static StreetPlan InsertBend(StreetPlan plan, int street, int bend, StreetPoint point)
    {
        var line = plan.Streets[street];
        var neighbor = line.Points.ElementAtOrDefault(Math.Max(bend - 1, 0));
        var added = point with { Country = neighbor.Country };

        return SetStreet(plan, street, line with { Points = [.. line.Points[..bend], added, .. line.Points[bend..]] });
    }

    /// <summary>
    /// Turns a bend into a junction, which becomes the last one. The rest of the street becomes the last street.
    /// </summary>
    public static StreetPlan Split(StreetPlan plan, int street, int bend)
    {
        var line = plan.Streets[street];
        var junction = plan.Junctions.Length;
        var changed = SetStreet(plan, street, line with { End = junction, Points = line.Points[..bend] });

        return changed with
        {
            Junctions = [.. plan.Junctions, line.Points[bend] with { Country = null }],
            Streets = [.. changed.Streets, line with { Start = junction, Points = line.Points[(bend + 1)..] }]
        };
    }

    public static StreetPlan RemoveBend(StreetPlan plan, int street, int bend)
    {
        var line = plan.Streets[street];
        return SetStreet(plan, street, line with { Points = RemoveAt(line.Points, bend) });
    }

    /// <summary>Removes a street and the junctions that no other one uses.</summary>
    public static StreetPlan RemoveStreet(StreetPlan plan, int street) =>
        RemoveUnusedJunctions(plan with { Streets = RemoveAt(plan.Streets, street) });

    /// <summary>Removes a junction with all of its streets.</summary>
    public static StreetPlan RemoveJunction(StreetPlan plan, int junction) => RemoveUnusedJunctions(plan with
    {
        Streets = [.. plan.Streets.Where(street => street.Start != junction && street.End != junction)]
    });

    /// <param name="plan">The old plan.</param>
    /// <param name="point">The index of the old block point, or null for a block without one.</param>
    /// <param name="replacement">The new block point, or null to remove the old one.</param>
    public static StreetPlan SetBlock(StreetPlan plan, int? point, BlockPoint? replacement)
    {
        BlockPoint[] others = point is { } index ? RemoveAt(plan.Blocks, index) : plan.Blocks;
        return plan with { Blocks = replacement is { } added ? [.. others, added] : others };
    }

    private static StreetPlan RemoveUnusedJunctions(StreetPlan plan)
    {
        var used = plan.Streets.SelectMany(street => (int[])[street.Start, street.End]).ToHashSet();

        // The first one stays, because the road from outside ends there.
        used.Add(0);
        var kept = Enumerable.Range(0, plan.Junctions.Length).Where(used.Contains).ToArray();

        return plan with
        {
            Junctions = [.. kept.Select(index => plan.Junctions[index])],
            Streets =
            [
                .. plan.Streets.Select(street => street with
                {
                    Start = Array.IndexOf(kept, street.Start), End = Array.IndexOf(kept, street.End)
                })
            ]
        };
    }

    private static T[] Replace<T>(T[] items, int index, T item)
    {
        var result = items.ToArray();
        result[index] = item;

        return result;
    }

    private static T[] RemoveAt<T>(T[] items, int index) => [.. items[..index], .. items[(index + 1)..]];
}
