namespace RacingGame.Simulation.Physics;

/// <summary>The contacts of one body, with a fixed capacity.</summary>
internal ref struct ContactList(Span<Contact> storage)
{
    private readonly Span<Contact> storage = storage;

    public int Count { get; private set; }

    public void Add(in Contact contact)
    {
        if (Count == storage.Length)
        {
            throw new InvalidOperationException($"A body has more than {storage.Length} contacts.");
        }

        storage[Count++] = contact;
    }
}
