using NUnit.Framework;
using RacingGame.Editor;

namespace RacingGame.Tests.Editor;

public sealed class EditHistoryTests
{
    [Test]
    public void ADragIsOneStep()
    {
        var history = new EditHistory<string>("start");
        history.Preview("on the way");
        history.Preview("end");
        history.Commit();

        history.Undo();
        Assert.That(history.Current, Is.EqualTo("start"));
        Assert.That(history.CanUndo, Is.False);

        history.Redo();
        Assert.That(history.Current, Is.EqualTo("end"));
        Assert.That(history.CanRedo, Is.False);
    }

    [Test]
    public void ANewChangeRemovesUndoneOnes()
    {
        var history = new EditHistory<string>("a");
        Change(history, "b");
        Change(history, "c");
        history.Undo();
        Change(history, "d");

        history.Redo();
        Assert.That(history.Current, Is.EqualTo("d"));

        history.Undo();
        Assert.That(history.Current, Is.EqualTo("b"));
    }

    [Test]
    public void UndoingBackToTheSavedStateLeavesNothingToSave()
    {
        var history = new EditHistory<string>("a");
        Change(history, "b");
        history.MarkSaved();
        Assert.That(history.HasUnsavedChanges, Is.False);

        Change(history, "c");
        Assert.That(history.HasUnsavedChanges);

        history.Undo();
        Assert.That(history.HasUnsavedChanges, Is.False);

        history.Undo();
        Assert.That(history.HasUnsavedChanges);
    }

    [Test]
    public void OldStepsAreForgotten()
    {
        var history = new EditHistory<string>("start");

        for (var i = 0; i < 150; i++)
        {
            Change(history, i.ToString());
        }

        for (var i = 0; i < 200; i++)
        {
            history.Undo();
        }

        Assert.That(history.Current, Is.EqualTo("49"));
    }

    private static void Change(EditHistory<string> history, string state)
    {
        history.Preview(state);
        history.Commit();
    }
}
