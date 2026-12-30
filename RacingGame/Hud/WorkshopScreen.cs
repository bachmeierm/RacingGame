using System.Numerics;
using RacingGame.Simulation.Progress;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Hud;

/// <summary>
/// The menu in the workshop: the parts on the left, what the selected one costs below them, and on the right how the
/// car drives with it. Does not allocate.
/// </summary>
internal sealed class WorkshopScreen
{
    private const float Margin = 70f;
    private const float ListTop = 190f;
    private const float ListWidth = 560f;
    private const float ListHeight = 640f;
    private const float ListPadding = 24f;
    private const float OfferTop = 850f;
    private const float OfferHeight = 150f;
    private const float ValuesWidth = 480f;
    private const float ValuesTop = 250f;
    private const float ValueHeight = 76f;

    private const float FlashStrength = 0.5f;
    private const float FlashRate = 7f;

    // How quickly the bars follow the values.
    private const float BarRate = 14f;

    private static readonly Value[] Values =
    [
        new("0 - 100 KM/H", " S", Decimals: 1, Worst: 5f, Best: 2f, car => car.SprintTime),
        new("100 - 200 KM/H", " S", Decimals: 1, Worst: 8.5f, Best: 2f, car => car.PassingTime),
        new("SPITZE", " KM/H", Decimals: 0, Worst: 210f, Best: 285f, car => car.TopSpeedKmh),
        new("GRIP", " G", Decimals: 2, Worst: 1.2f, Best: 1.7f, car => car.Grip),
        new("BREMSWEG", " M", Decimals: 1, Worst: 39f, Best: 27f, car => car.BrakingDistance),
        new("LENKUNG", " S", Decimals: 2, Worst: 0.24f, Best: 0.12f, car => car.SteeringTime),
        new("BOOST", " KM/H", Decimals: 0, Worst: 40f, Best: 185f, car => car.BoostSpeed * 3.6f)
    ];

    private readonly MenuList list = new(GetPosition(ListTop + 26f), ListWidth - 2f * ListPadding);
    private readonly MenuEntry[] entries = new MenuEntry[TuningCatalog.Parts.Length + 1];
    private readonly HudMessage message = new(y: 890f, size: 60f);
    private readonly float[] currentBars = new float[Values.Length];
    private readonly float[] nextBars = new float[Values.Length];
    private TuningPart? boughtPart;
    private float messageTime;
    private float flash;

    /// <summary>The selected part, or null for the way out.</summary>
    public TuningPart? Part =>
        list.Selected < TuningCatalog.Parts.Length ? TuningCatalog.Parts[list.Selected] : null;

    /// <summary>Must be called when the car enters the workshop.</summary>
    public void Open()
    {
        list.Open();
        messageTime = 0f;
        flash = 0f;
    }

    /// <param name="input">What the player does.</param>
    /// <param name="tuning">The parts.</param>
    /// <param name="career">The money and the won races.</param>
    /// <param name="windowSize">The size of the window in pixels.</param>
    /// <returns>True if the selected line is used.</returns>
    public bool Update(in MenuInput input, CarTuning tuning, Career career, Vector2 windowSize)
    {
        foreach (var part in TuningCatalog.Parts)
        {
            entries[(int)part] = new MenuEntry(
                TuningNames.Get(part), Stage: tuning.GetStage(part), UnlockedStage: career.GetUnlockedStage(part));
        }

        entries[^1] = new MenuEntry("RAUSFAHREN");

        return list.Update(input, entries, windowSize.Y / HudCanvas.Height) != 0;
    }

    /// <summary>Celebrates a new part.</summary>
    public void ShowPurchase(TuningPart part)
    {
        boughtPart = part;
        messageTime = 1.6f;
        flash = 1f;
    }

    public void Draw(HudCanvas canvas, CarTuning tuning, Career career)
    {
        Span<char> buffer = stackalloc char[48];
        canvas.DrawText(new Vector2(Margin, 50f), "WERKSTATT", size: 110f, HudColors.White, glow: 0.7f);
        canvas.DrawText(
            new Vector2(canvas.Width - Margin, 74f),
            new HudLine(buffer).AddMoney(career.Money.Saved).Text,
            size: 64f,
            HudColors.Green,
            alignment: 1f,
            glow: 0.5f);

        canvas.DrawPanel(new Vector2(Margin, ListTop), new Vector2(ListWidth, ListHeight), HudColors.Magenta, 0.75f);
        list.Draw(canvas, entries);

        if (Part is { } part)
        {
            DrawOffer(canvas, part, tuning, career, buffer);
        }

        DrawValues(canvas, tuning, buffer);

        if (messageTime > 0f && boughtPart is { } bought)
        {
            messageTime -= canvas.DeltaTime;
            message.Show(
                new HudLine(buffer).Add(TuningNames.Get(bought)).Add(" STUFE ").Add(tuning.GetStage(bought)).Text,
                HudColors.Cyan);
        }

        message.Draw(canvas);

        // Everything lights up for a moment.
        if (flash > 0.01f)
        {
            canvas.FillRectangle(
                Vector2.Zero,
                new Vector2(canvas.Width, HudCanvas.Height),
                HudColors.WithOpacity(HudColors.White, flash * FlashStrength));
            flash *= MathF.Exp(-FlashRate * canvas.DeltaTime);
        }
    }

    /// <returns>The place at this height next to the leaning edge of the list.</returns>
    private static Vector2 GetPosition(float y) =>
        new(Margin + ListPadding + (ListTop + ListHeight - y) * HudCanvas.Lean - 30f, y);

    private static void DrawOffer(
        HudCanvas canvas, TuningPart part, CarTuning tuning, Career career, Span<char> buffer)
    {
        var offer = tuning.GetOffer(part);
        var color = offer switch
        {
            TuningOffer.Available => HudColors.Green,
            TuningOffer.Complete => HudColors.Cyan,
            _ => HudColors.Red
        };
        var corner = new Vector2(Margin - 4f, OfferTop);
        canvas.DrawPanel(corner, new Vector2(ListWidth, OfferHeight), color, 0.9f);
        canvas.DrawText(corner + new Vector2(44f, 12f), TuningNames.GetEffect(part), size: 26f, HudColors.Gray);

        var first = corner + new Vector2(36f, 46f);
        var second = corner + new Vector2(28f, 100f);
        var stage = new HudLine(buffer).Add("STUFE ").Add(tuning.GetStage(part) + 1).Text;

        if (offer == TuningOffer.Complete)
        {
            canvas.DrawText(first, "VOLL AUSGEBAUT", size: 44f, color, glow: 0.4f);
            return;
        }

        canvas.DrawText(first, stage, size: 44f, HudColors.White);

        if (offer == TuningOffer.Locked)
        {
            canvas.DrawText(
                first + new Vector2(ListWidth - 60f, 0f), "GESPERRT", size: 44f, color, alignment: 1f, glow: 0.4f);
            canvas.DrawText(
                second,
                new HudLine(buffer).Add("GEWINNE ").Add(career.FindUnlockingRace(part)!.Name).Text,
                size: 30f,
                HudColors.Amber);
            return;
        }

        var price = tuning.GetPrice(part);
        canvas.DrawText(
            first + new Vector2(ListWidth - 60f, 0f),
            new HudLine(buffer).AddMoney(price).Text,
            size: 44f,
            color,
            alignment: 1f,
            glow: 0.4f);
        canvas.DrawText(
            second,
            offer == TuningOffer.Available
                ? "ENTER / A  EINBAUEN"
                : new HudLine(buffer).Add("DIR FEHLEN ").AddMoney(price - career.Money.Saved).Text,
            size: 30f,
            HudColors.White);
    }

    private void DrawValues(HudCanvas canvas, CarTuning tuning, Span<char> buffer)
    {
        var height = Values.Length * ValueHeight + 34f;
        var corner = new Vector2(canvas.Width - Margin - ValuesWidth - height * HudCanvas.Lean, ValuesTop);
        canvas.DrawPanel(corner, new Vector2(ValuesWidth, height), HudColors.Cyan);
        var next = Part is { } part ? tuning.GetNextPerformance(part) : tuning.Performance;
        var follow = 1f - MathF.Exp(-BarRate * canvas.DeltaTime);

        for (var i = 0; i < Values.Length; i++)
        {
            var value = Values[i];
            var (now, then) = (value.Get(tuning.Performance), value.Get(next));
            currentBars[i] += (value.GetShare(now) - currentBars[i]) * follow;
            nextBars[i] += (value.GetShare(then) - nextBars[i]) * follow;

            var y = 18f + i * ValueHeight;
            var left = corner + new Vector2(30f + (height - y) * HudCanvas.Lean - 10f, y);
            var right = left + new Vector2(ValuesWidth - 62f, 0f);
            canvas.DrawText(left, value.Name, size: 26f, HudColors.Gray);

            // The new value takes the place of the old one.
            var changes = then != now;
            canvas.DrawText(
                right,
                new HudLine(buffer).Add(then, value.Decimals).Add(value.Unit).Text,
                size: 32f,
                changes ? HudColors.Green : HudColors.White,
                alignment: 1f,
                glow: changes ? 0.5f : 0f);

            var bar = left + new Vector2(-8f, 40f);
            const float width = ValuesWidth - 62f;
            canvas.DrawBar(bar, new Vector2(width, 14f), nextBars[i], HudColors.Green);
            canvas.DrawBar(bar, new Vector2(width * currentBars[i], 14f), share: 1f, HudColors.Cyan);
        }
    }

    /// <summary>A property of the car that has a bar.</summary>
    /// <param name="Name">What it is called.</param>
    /// <param name="Unit">Follows the number.</param>
    /// <param name="Decimals">The digits behind the comma.</param>
    /// <param name="Worst">The value for an empty bar.</param>
    /// <param name="Best">The value for a full bar.</param>
    /// <param name="Get">Reads the value.</param>
    private sealed record Value(
        string Name, string Unit, int Decimals, float Worst, float Best, Func<CarPerformance, float> Get)
    {
        public float GetShare(float value) => Math.Clamp((value - Worst) / (Best - Worst), 0.02f, 1f);
    }
}
