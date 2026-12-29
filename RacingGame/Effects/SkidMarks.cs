using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Effects;

/// <summary>
/// The rubber that sliding tires leave on firm ground. The marks consist of short pieces, whose number is limited: new
/// ones replace the oldest.
/// </summary>
internal sealed class SkidMarks
{
    public const int Capacity = 8192;

    private const float HalfWidth = 0.11f;

    // Long enough to last, short enough to follow curves and bumps.
    private const float PieceLength = 1f;

    // A tire that has moved further within a step was placed somewhere else.
    private const float MaxStepLength = 2f;

    // Shorter pieces have no reliable direction.
    private const float MinLength = 0.05f;

    // The share of the lifetime after which marks fade out.
    private const float FadeStart = 0.8f;

    // Beyond this distance to the camera in meters, marks are too flat to be visible.
    private const float VisibleDistance = 300f;

    private readonly Piece[] pieces = new Piece[Capacity];
    private readonly SkidMarkInstance[] instances = new SkidMarkInstance[Capacity];

    // The number of the piece that each tire is extending, counted since the start.
    private readonly long?[] openPieces;
    private long pieceCount;
    private double time;

    /// <param name="vehicleCount">The number of vehicles that can leave marks.</param>
    public SkidMarks(int vehicleCount)
    {
        openPieces = new long?[vehicleCount * Vehicle.WheelCount];
    }

    /// <summary>Must be called once per step of the simulation before the tires.</summary>
    public void Advance(float deltaTime) => time += deltaTime;

    /// <summary>Extends the mark of a tire up to its contact.</summary>
    /// <param name="tire">The index of the tire among those of all vehicles.</param>
    /// <param name="contact">Where the tire is now.</param>
    /// <param name="opacity">How dark the mark is, from 0 to 1.</param>
    public void Extend(int tire, in TireContact contact, float opacity)
    {
        if (openPieces[tire] is not { } number || !IsStored(number))
        {
            // Starts transparent and gets darker along the first piece.
            Open(tire, contact.Position, side: null, opacity: 0f);
            return;
        }

        ref var piece = ref pieces[number % Capacity];

        if ((contact.Position - piece.End).Length() > MaxStepLength)
        {
            Close(tire);
            return;
        }

        var movement = contact.Position - piece.Start;
        var length = movement.Length();

        if (length < MinLength)
        {
            return;
        }

        piece.End = contact.Position;
        piece.Normal = contact.Normal;
        piece.EndSide = Vector3.Normalize(Vector3.Cross(movement, contact.Normal)) * HalfWidth;
        piece.EndOpacity = opacity;
        piece.Time = time;

        if (length >= PieceLength)
        {
            Open(tire, piece.End, piece.EndSide, opacity);
        }
    }

    /// <summary>Lets the mark of a tire end where it is, if there is one.</summary>
    public void Close(int tire)
    {
        if (openPieces[tire] is { } number && IsStored(number))
        {
            pieces[number % Capacity].EndOpacity = 0f;
        }

        openPieces[tire] = null;
    }

    public void Clear()
    {
        Array.Clear(pieces);
        Array.Clear(openPieces);
    }

    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="lifetime">How long marks stay in seconds.</param>
    /// <returns>The marks relative to the camera. Only valid until the next call.</returns>
    public ReadOnlySpan<SkidMarkInstance> CreateInstances(WorldPosition cameraPosition, float lifetime)
    {
        var count = 0;

        foreach (ref readonly var piece in pieces.AsSpan())
        {
            if (piece.EndSide == Vector3.Zero)
            {
                continue;
            }

            var start = piece.Start - cameraPosition;
            var age = (float)(time - piece.Time) / lifetime;

            if (age >= 1f || start.LengthSquared() > VisibleDistance * VisibleDistance)
            {
                continue;
            }

            var visibility = MathF.Min((1f - age) / (1f - FadeStart), 1f);

            instances[count++] = new SkidMarkInstance(
                start,
                piece.StartSide ?? piece.EndSide,
                piece.End - cameraPosition,
                piece.EndSide,
                piece.Normal,
                piece.StartOpacity * visibility,
                piece.EndOpacity * visibility);
        }

        return instances.AsSpan(0, count);
    }

    private bool IsStored(long number) => number >= pieceCount - Capacity;

    private void Open(int tire, WorldPosition position, Vector3? side, float opacity)
    {
        pieces[pieceCount % Capacity] = new Piece
        {
            Start = position,
            End = position,
            StartSide = side,
            StartOpacity = opacity
        };
        openPieces[tire] = pieceCount++;
    }

    /// <summary>Uses fields, because the values change in place.</summary>
    private struct Piece
    {
        public WorldPosition Start;
        public WorldPosition End;

        // From the middle to the right edge. The first piece of a mark has no predecessor that defines its start.
        public Vector3? StartSide;

        // Zero until the piece has a direction.
        public Vector3 EndSide;

        public Vector3 Normal;
        public float StartOpacity;
        public float EndOpacity;
        public double Time;
    }
}
