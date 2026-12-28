using System.Numerics;
using NUnit.Framework;
using RacingGame.Editor;
using RacingGame.Simulation.Roads;

namespace RacingGame.Tests.Editor;

public sealed class RoadEditingTests
{
    private readonly RoadPoint[] points = RoadFile.Load(Tuning.DataFolder.GetPath("test-road.json"));

    [Test]
    public void InsertedPointsLieOnTheRoad()
    {
        for (var i = 0; i < points.Length - 1; i++)
        {
            var changed = RoadEditing.InsertAfter(points, TestData.Road, i);
            var added = changed[i + 1].GetPosition();
            var closest = TestData.Road.Samples[RoadEditing.FindClosestSample(TestData.Road, added)];

            Assert.That(changed, Has.Length.EqualTo(points.Length + 1));
            Assert.That((closest.Center - added).Length(), Is.LessThan(0.001f));
            Assert.That(changed[i], Is.EqualTo(points[i]));
            Assert.That(changed[i + 2], Is.EqualTo(points[i + 1]));
        }
    }

    [Test]
    public void TheRoadContinuesStraightBehindItsEnd()
    {
        var last = points.Length - 1;
        var changed = RoadEditing.InsertAfter(points, TestData.Road, last);
        var direction = changed[last + 1].GetPosition() - points[last].GetPosition();

        Assert.That(direction.Length(), Is.EqualTo(40f).Within(0.01f));
        Assert.That(
            Vector3.Dot(Vector3.Normalize(direction), TestData.Road.Samples[^1].Forward), Is.EqualTo(1f).Within(1e-4f));
    }

    [Test]
    public void ChangesOnlyApplyToTheSelection()
    {
        var changed = RoadEditing.Move(points, new PointSelection(3, 2), new Vector3(1f, 2f, 3f));

        for (var i = 0; i < points.Length; i++)
        {
            var offset = changed[i].GetPosition() - points[i].GetPosition();
            Assert.That(offset, Is.EqualTo(i is 3 or 4 ? new Vector3(1f, 2f, 3f) : Vector3.Zero));
        }
    }

    [Test]
    public void TwoPointsAlwaysRemain()
    {
        Assert.That(RoadEditing.Remove(points, new PointSelection(1, 3)), Has.Length.EqualTo(points.Length - 3));
        Assert.That(RoadEditing.Remove(points, new PointSelection(0, points.Length - 1)), Is.SameAs(points));
    }

    [Test]
    public void SelectionsGrowInBothDirections()
    {
        var selection = new PointSelection(5, 2);

        Assert.That(selection.ExtendTo(9), Is.EqualTo(new PointSelection(5, 5)));
        Assert.That(selection.ExtendTo(2), Is.EqualTo(new PointSelection(2, 5)));
        Assert.That(selection.ExtendTo(6), Is.EqualTo(selection));
        Assert.That(default(PointSelection).ExtendTo(4), Is.EqualTo(new PointSelection(4, 1)));
        Assert.That(selection.Limit(6), Is.EqualTo(new PointSelection(5, 1)));
        Assert.That(selection.Limit(5).IsEmpty);
        Assert.That(default(PointSelection).Contains(0), Is.False);
    }
}
