namespace RacingGame.Editor;

/// <summary>The states of something that is edited in steps. The states must not change themselves.</summary>
internal sealed class EditHistory<T>(T initial)
    where T : class
{
    // Every step may contain a whole terrain.
    private const int MaxSteps = 100;

    private readonly List<T> undoSteps = [];
    private readonly Stack<T> redoSteps = [];
    private T committed = initial;

    /// <summary>The latest state, including a change that is still going on.</summary>
    public T Current { get; private set; } = initial;

    public T Saved { get; private set; } = initial;

    public bool HasUnsavedChanges => !ReferenceEquals(Current, Saved);

    public bool CanUndo => undoSteps.Count > 0 || !ReferenceEquals(Current, committed);

    public bool CanRedo => redoSteps.Count > 0;

    /// <summary>Shows a state while a change goes on. Only the last one before a commit becomes a step.</summary>
    public void Preview(T state)
    {
        Current = state;
    }

    /// <summary>Ends a change, so that it can be undone as a whole.</summary>
    public void Commit()
    {
        if (ReferenceEquals(Current, committed))
        {
            return;
        }

        if (undoSteps.Count == MaxSteps)
        {
            undoSteps.RemoveAt(0);
        }

        undoSteps.Add(committed);
        redoSteps.Clear();
        committed = Current;
    }

    public void Undo()
    {
        Commit();

        if (undoSteps.Count > 0)
        {
            redoSteps.Push(committed);
            committed = Current = undoSteps[^1];
            undoSteps.RemoveAt(undoSteps.Count - 1);
        }
    }

    public void Redo()
    {
        Commit();

        if (redoSteps.TryPop(out var state))
        {
            undoSteps.Add(committed);
            committed = Current = state;
        }
    }

    public void MarkSaved()
    {
        Commit();
        Saved = Current;
    }
}
