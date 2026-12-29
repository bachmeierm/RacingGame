using System.Numerics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Drivers;

/// <summary>Knows where a vehicle is on a racing line.</summary>
internal sealed class LineTracker
{
    /// <summary>A vehicle that is further above or below the line has left the road. In meters.</summary>
    public const float MaxHeightDifference = 4f;

    /// <param name="vehicle">The vehicle to follow.</param>
    /// <param name="line">The line.</param>
    public LineTracker(Vehicle vehicle, IDrivingLine line)
    {
        Vehicle = vehicle;
        Line = line;
        Find();
    }

    public Vehicle Vehicle { get; }

    /// <summary>Can be replaced at any time by another line along the same road.</summary>
    public IDrivingLine Line { get; set; }

    /// <summary>The index of the closest point of the line.</summary>
    public int Closest { get; private set; }

    public ref readonly RacingLinePoint Point => ref Line.Points[Closest];

    /// <summary>How far the vehicle is to the right of the line in meters.</summary>
    public float Offset => Vector3.Dot(Vehicle.Body.Pose.Position - Point.Position, Point.Right);

    /// <summary>The distance from the start of the line in meters.</summary>
    public float Distance =>
        Point.Distance + Vector3.Dot(Vehicle.Body.Pose.Position - Point.Position, Point.Forward);

    /// <summary>Whether the vehicle fell off the road. It would not come back on its own.</summary>
    public bool IsBelowRoad => Point.Position.Y - Vehicle.Body.Pose.Position.Y > MaxHeightDifference;

    /// <summary>Finds the place on the line after the vehicle was moved. Checks all points.</summary>
    public void Find()
    {
        Closest = 0;

        for (var i = 1; i < Line.Points.Length; i++)
        {
            if (GetDistanceSquared(i) < GetDistanceSquared(Closest))
            {
                Closest = i;
            }
        }
    }

    /// <summary>Follows the vehicle from its last place, without jumping to another part of the road.</summary>
    public void Follow()
    {
        while (Closest < Line.Points.Length - 1 && GetDistanceSquared(Closest + 1) <= GetDistanceSquared(Closest))
        {
            Closest++;
        }

        while (Closest > 0 && GetDistanceSquared(Closest - 1) < GetDistanceSquared(Closest))
        {
            Closest--;
        }
    }

    /// <summary>Keeps the place when the line loses points at its start.</summary>
    public void RemovePoints(int count) => Closest = Math.Max(Closest - count, 0);

    /// <returns>The point of the line that is this far ahead of the vehicle, at most its end.</returns>
    public ref readonly RacingLinePoint GetPointAhead(float distance)
    {
        var points = Line.Points;
        var end = Point.Distance + distance;
        var index = Closest;

        while (index < points.Length - 1 && points[index].Distance < end)
        {
            index++;
        }

        return ref points[index];
    }

    private float GetDistanceSquared(int index) =>
        (Line.Points[index].Position - Vehicle.Body.Pose.Position).LengthSquared();
}
