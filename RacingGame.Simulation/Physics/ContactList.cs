using System.Numerics;

namespace RacingGame.Simulation.Physics;

/// <summary>The contacts between a body and one obstacle, with a fixed capacity.</summary>
internal ref struct ContactList(Span<Contact> storage)
{
    // Contacts closer than this with nearly the same normal are the same one, found by neighboring triangles.
    private const float MergeDistance = 0.02f;
    private const float MergeAlignment = 0.9999f;

    private readonly Span<Contact> storage = storage;

    public int Count { get; private set; }

    public void Add(in Contact contact)
    {
        if (Count == storage.Length)
        {
            throw new InvalidOperationException($"Two objects have more than {storage.Length} contacts.");
        }

        storage[Count++] = contact;
    }

    /// <summary>
    /// Adds a contact with a mesh, whose number of triangles is not limited. Keeps the deeper one of equal contacts,
    /// and the deepest ones if there are too many.
    /// </summary>
    public void Merge(in Contact contact)
    {
        var shallowest = 0;

        for (var i = 0; i < Count; i++)
        {
            ref var existing = ref storage[i];

            if (Vector3.DistanceSquared(existing.Offset, contact.Offset) < MergeDistance * MergeDistance &&
                Vector3.Dot(existing.Normal, contact.Normal) > MergeAlignment)
            {
                if (contact.Separation < existing.Separation)
                {
                    existing = contact;
                }

                return;
            }

            if (existing.Separation > storage[shallowest].Separation)
            {
                shallowest = i;
            }
        }

        if (Count < storage.Length)
        {
            storage[Count++] = contact;
        }
        else if (contact.Separation < storage[shallowest].Separation)
        {
            storage[shallowest] = contact;
        }
    }
}
