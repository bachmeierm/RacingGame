using System.Numerics;
using RacingGame.Simulation.Progress;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Hud;

/// <summary>
/// The menu in the workshop: the lines on the left, what the selected one costs below them, and for the performance on
/// the right how the car drives with it. Does not allocate.
/// </summary>
/// <param name="tuning">The parts that change how the car drives.</param>
/// <param name="styling">The parts that change how it looks.</param>
/// <param name="career">The money and the won races.</param>
internal sealed class WorkshopScreen(CarTuning tuning, CarStyling styling, Career career)
{
    // How far one press changes the paint.
    private const float HueStep = 1f / 36f;
    private const float ShadeStep = 0.05f;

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

    private static readonly StylePart[] StyleParts = Enum.GetValues<StylePart>();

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
    private readonly MenuEntry[] startEntries =
        [new("LEISTUNG"), new("LACK"), new("OPTIK"), new("RAUSFAHREN")];

    private readonly MenuEntry[] performanceEntries = new MenuEntry[TuningCatalog.Parts.Length + 1];
    private readonly MenuEntry[] paintEntries = new MenuEntry[5];
    private readonly MenuEntry[] styleEntries = new MenuEntry[StyleParts.Length + 1];
    private readonly HudMessage message = new(y: 890f, size: 60f);
    private readonly float[] currentBars = new float[Values.Length];
    private readonly float[] nextBars = new float[Values.Length];
    private Page page;
    private string purchase = "";
    private float messageTime;
    private float flash;

    /// <summary>The selected part for the performance, or null for something else.</summary>
    public TuningPart? Part => page == Page.Performance && list.Selected < TuningCatalog.Parts.Length
        ? TuningCatalog.Parts[list.Selected]
        : null;

    /// <summary>The selected part for the look, or null for something else.</summary>
    public StylePart? StylePart =>
        page == Page.Style && list.Selected < StyleParts.Length ? StyleParts[list.Selected] : null;

    /// <summary>What the camera has to show.</summary>
    public WorkshopView View => (Part, StylePart) switch
    {
        ({ } part, _) => (WorkshopView)part,
        (_, { } part) => WorkshopView.Rims + (int)part,
        _ => page == Page.Paint ? WorkshopView.Paint : WorkshopView.Overview
    };

    public int SelectedLine => list.Selected;

    private MenuEntry[] Entries => page switch
    {
        Page.Performance => performanceEntries,
        Page.Paint => paintEntries,
        Page.Style => styleEntries,
        _ => startEntries
    };

    /// <summary>Must be called when the car enters the workshop.</summary>
    public void Open()
    {
        page = Page.Start;
        list.Open();
        messageTime = 0f;
        flash = 0f;
    }

    /// <param name="input">What the player does.</param>
    /// <param name="windowSize">The size of the window in pixels.</param>
    public WorkshopCommand Update(in MenuInput input, Vector2 windowSize)
    {
        WriteEntries();
        var direction = list.Update(input, Entries, windowSize.Y / HudCanvas.Height);
        var command = GetCommand(direction, input.GoesBack);

        // The paint may be another one now, or the page.
        WriteEntries();

        return command;
    }

    /// <summary>Celebrates a new part. Allocates memory.</summary>
    /// <param name="text">What was bought.</param>
    public void ShowPurchase(string text)
    {
        purchase = text;
        messageTime = 1.6f;
        flash = 1f;
    }

    public void Draw(HudCanvas canvas)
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
        list.Draw(canvas, Entries);

        if (Part is { } part)
        {
            DrawOffer(canvas, part, buffer);
        }
        else if (StylePart is { } stylePart)
        {
            DrawOffer(canvas, stylePart, buffer);
        }
        else if (page == Page.Paint)
        {
            DrawPaintOffer(canvas, buffer);
        }

        if (page == Page.Performance)
        {
            DrawValues(canvas, buffer);
        }

        if (messageTime > 0f)
        {
            messageTime -= canvas.DeltaTime;
            message.Show(purchase, HudColors.Cyan);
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

    private static Vector2 DrawOfferPanel(HudCanvas canvas, ReadOnlySpan<char> hint, uint color)
    {
        var corner = new Vector2(Margin - 4f, OfferTop);
        canvas.DrawPanel(corner, new Vector2(ListWidth, OfferHeight), color, 0.9f);
        canvas.DrawText(corner + new Vector2(44f, 12f), hint, size: 26f, HudColors.Gray);

        return corner + new Vector2(36f, 46f);
    }

    private void WriteEntries()
    {
        foreach (var part in TuningCatalog.Parts)
        {
            performanceEntries[(int)part] = new MenuEntry(
                TuningNames.Get(part), Stage: tuning.GetStage(part), UnlockedStage: career.GetUnlockedStage(part));
        }

        foreach (var part in StyleParts)
        {
            styleEntries[(int)part] = new MenuEntry(
                StyleNames.Get(part), StyleNames.Get(part, styling.Shown.Get(part)));
        }

        var paint = styling.Shown;
        paintEntries[0] = new MenuEntry("FARBTON", Share: paint.Hue);
        paintEntries[1] = new MenuEntry("SÄTTIGUNG", Share: paint.Saturation);
        paintEntries[2] = new MenuEntry("HELLIGKEIT", Share: paint.Brightness);
        paintEntries[3] = new MenuEntry("FINISH", paint.IsMatte ? "MATT" : "GLANZ");
        performanceEntries[^1] = paintEntries[^1] = styleEntries[^1] = new MenuEntry("ZURÜCK");
    }

    private WorkshopCommand GetCommand(int direction, bool goesBack)
    {
        if (goesBack || (direction != 0 && list.Selected == Entries.Length - 1))
        {
            if (page == Page.Start)
            {
                return WorkshopCommand.DriveOut;
            }

            // What is not paid does not stay.
            styling.Reset();
            list.Open(selected: (int)page - 1);
            page = Page.Start;

            return WorkshopCommand.None;
        }

        if (direction == 0)
        {
            return WorkshopCommand.None;
        }

        if (page == Page.Start)
        {
            page = (Page)(list.Selected + 1);
            list.Open();

            return WorkshopCommand.None;
        }

        if (list.IsConfirmed)
        {
            return page switch
            {
                Page.Performance => WorkshopCommand.MountPart,
                Page.Paint => WorkshopCommand.Paint,
                _ => WorkshopCommand.MountStyle
            };
        }

        if (page == Page.Paint)
        {
            MixPaint(direction);

            return WorkshopCommand.None;
        }

        styling.ShowNext(StyleParts[list.Selected], direction);

        return WorkshopCommand.ShowVariant;
    }

    private void MixPaint(int direction)
    {
        var paint = styling.Shown;
        styling.ShowPaint(list.Selected switch
        {
            // The colors form a circle.
            0 => paint with { Hue = (paint.Hue + direction * HueStep + 1f) % 1f },
            1 => paint with { Saturation = Math.Clamp(paint.Saturation + direction * ShadeStep, 0f, 1f) },
            2 => paint with { Brightness = Math.Clamp(paint.Brightness + direction * ShadeStep, 0f, 1f) },
            _ => paint with { IsMatte = !paint.IsMatte }
        });
    }

    private void DrawOffer(HudCanvas canvas, StylePart part, Span<char> buffer) => DrawStyleOffer(
        canvas,
        "LINKS / RECHTS  ANSCHAUEN",
        StyleNames.Get(part, styling.Shown.Get(part)),
        styling.IsMounted(part) ? null : styling.GetPrice(part),
        "ENTER / A  EINBAUEN",
        buffer);

    private void DrawPaintOffer(HudCanvas canvas, Span<char> buffer) => DrawStyleOffer(
        canvas,
        "LINKS / RECHTS  MISCHEN",
        styling.HasNewPaint ? "NEUER LACK" : "DEIN LACK",
        styling.HasNewPaint ? styling.PaintPrice : null,
        "ENTER / A  LACKIEREN",
        buffer);

    /// <param name="canvas">Receives it.</param>
    /// <param name="hint">What the player can do.</param>
    /// <param name="name">What is visible on the car.</param>
    /// <param name="price">What it costs, 0 if the player owns it, or null if it is mounted.</param>
    /// <param name="call">How to get it.</param>
    /// <param name="buffer">For the texts.</param>
    private void DrawStyleOffer(
        HudCanvas canvas, string hint, string name, int? price, string call, Span<char> buffer)
    {
        var missing = (price ?? 0) - career.Money.Saved;
        var color = price == null ? HudColors.Cyan : missing > 0 ? HudColors.Red : HudColors.Green;
        var first = DrawOfferPanel(canvas, hint, color);
        canvas.DrawText(first, name, size: 44f, HudColors.White);
        canvas.DrawText(
            first + new Vector2(ListWidth - 60f, 0f),
            price switch
            {
                null => "EINGEBAUT",
                0 => "GEHÖRT DIR",
                { } cost => new HudLine(buffer).AddMoney(cost).Text
            },
            size: 44f,
            color,
            alignment: 1f,
            glow: 0.4f);

        if (price != null)
        {
            canvas.DrawText(
                first + new Vector2(-8f, 54f),
                missing > 0 ? new HudLine(buffer).Add("DIR FEHLEN ").AddMoney(missing).Text : call,
                size: 30f,
                HudColors.White);
        }
    }

    private void DrawOffer(HudCanvas canvas, TuningPart part, Span<char> buffer)
    {
        var offer = tuning.GetOffer(part);
        var color = offer switch
        {
            TuningOffer.Available => HudColors.Green,
            TuningOffer.Complete => HudColors.Cyan,
            _ => HudColors.Red
        };
        var first = DrawOfferPanel(canvas, TuningNames.GetEffect(part), color);
        var second = first + new Vector2(-8f, 54f);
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

    private void DrawValues(HudCanvas canvas, Span<char> buffer)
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

    /// <summary>What the list shows. The start leads to the others in this order.</summary>
    private enum Page
    {
        Start,
        Performance,
        Paint,
        Style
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
