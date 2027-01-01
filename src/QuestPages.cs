using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Presentation.Ui;

namespace HerosTrial;

/// <summary>A quest drawn in a rectangle: its card, or its goals one under the other.</summary>
internal static class QuestDrawing
{
    public static string Title(Quest quest) => quest.Kind switch
    {
        QuestKind.Bingo => quest.Day == null ? "Bingo" : $"Bingo of {quest.Day}",
        QuestKind.Endless => "Quest without end",
        _ => $"{(quest.Day == null ? "Your quest" : $"Quest of {quest.Day}")}{(quest.Goals.Count == 1 ? "" : $": {quest.Goals.Count} goals")}",
    };

    public static string About(Quest quest)
    {
        string what = quest.Kind switch
        {
            QuestKind.Bingo => quest.Lines == 1 ? "Five in a row wins: across, down or from corner to corner" : quest.Lines == Quest.AllLines.Length ? "The whole card wins" : $"{quest.Lines} lines win: across, down or from corner to corner",
            QuestKind.Endless => "Each goal reached gives more time. How many before the clock runs out?",
            _ => quest.Goals.Count == 1 ? "As fast as you can" : "In any order, as fast as you can",
        };
        return quest.Day == null ? what : what + (quest.Day == Codes.DayOf(Codes.Today) ? " (the same goals for everybody today)" : " (everybody had the same goals that day)");
    }

    /// <summary>The trial's code, in the corner of a page.</summary>
    public static void Code(UiPainter p, Run run, float right, float y)
    {
        if (run.Code is not { } code)
            return;
        p.TextRight("The code for your friends", right, y, UiTheme.Dim, UiTextSize.Small);
        p.TextRight(code, right, y + p.LineHeight(UiTextSize.Small), UiTheme.GoldLight, UiTextSize.Small);
    }

    public static void Draw(UiPainter p, Rectangle area, Run run)
    {
        if (run.Quest.Kind == QuestKind.Bingo)
            Card(p, area, run.Quest);
        else
            List(p, area, run.Quest);
    }

    /// <summary>Where it stands: "4 done, 21 to do" and the lines of a card, "2 of 5 done".</summary>
    public static string Count(Quest quest) => quest.Kind switch
    {
        QuestKind.Bingo => $"{quest.Reached} done, {quest.Goals.Count - quest.Reached} to do   Lines {quest.Made.Count()}/{quest.Lines}",
        QuestKind.Goals => $"{quest.Reached} of {quest.Goals.Count} done",
        _ => $"{quest.Reached} done",
    };

    // The box of a goal: empty, it is to do; green with its check mark, it is done.
    private static void Box(UiPainter p, float x, float middle, float side, bool done, bool onGreen = false)
    {
        var box = new Rectangle((int)x, (int)(middle - side / 2), (int)side, (int)side);
        var ink = onGreen ? UiTheme.Ok : UiTheme.Top;
        p.Fill(box, !done ? UiTheme.BarBack : onGreen ? UiTheme.Top : UiTheme.Ok);
        p.Frame(box, !done ? UiTheme.Dim : onGreen ? UiTheme.Top : UiTheme.Ok, Math.Max(1, (int)MathF.Round(side / 9)));
        if (!done)
            return;
        var c = new Vector2(box.Center.X, box.Center.Y);
        p.Line(c + new Vector2(-side * 0.28f, 0), c + new Vector2(-side * 0.06f, side * 0.24f), side * 0.16f, ink);
        p.Line(c + new Vector2(-side * 0.06f, side * 0.24f), c + new Vector2(side * 0.3f, -side * 0.24f), side * 0.16f, ink);
    }

    // How far it is: a bar behind its figures.
    private static void Bar(UiPainter p, Rectangle r, GoalRecord at)
    {
        p.Fill(r, UiTheme.BarBack);
        if (at.Goal is { Target: > 1 } goal && at.Now > 0)
            p.Fill(new(r.X, r.Y, (int)(r.Width * Math.Min(1f, (float)at.Now / goal.Target)), r.Height), UiTheme.Gold * 0.45f);
    }

    /// <summary>The card, each goal in its cell; small: over the game, with no foot that says where each one stands.</summary>
    public static void Card(UiPainter p, Rectangle area, Quest quest, bool small = false)
    {
        float S = p.S, gap = (small ? 2 : 5) * S, w = (area.Width - gap * (Quest.Side - 1)) / Quest.Side, h = (area.Height - gap * (Quest.Side - 1)) / Quest.Side;
        float line = p.LineHeight(UiTextSize.Small), foot = small ? 0 : line + 4 * S, side = line * 0.72f;
        var inLine = quest.Made.SelectMany(l => l).ToHashSet();
        for (int i = 0; i < quest.Goals.Count; i++)
        {
            var at = quest.Goals[i];
            bool done = at.Reached;
            var cell = new Rectangle((int)(area.X + i % Quest.Side * (w + gap)), (int)(area.Y + i / Quest.Side * (h + gap)), (int)w, (int)h);
            var color = inLine.Contains(i) ? UiTheme.Gold : UiTheme.Ok;
            p.Panel(cell);
            if (done)
                p.Fill(cell, color * 0.38f);
            else if (small && at.Goal is { Target: > 1 } goal && at.Now > 0)   // (how far it is)
                p.Fill(new(cell.X, cell.Y, (int)(cell.Width * Math.Min(1f, (float)at.Now / goal.Target)), cell.Height), UiTheme.Gold * 0.3f);
            float room = h - foot - (small ? 2 : 6) * S;
            // (a name too long for its cell: in two or three words, never cut)
            int most = Math.Max(1, (int)(room / line));
            string brief = at.Goal?.Brief ?? "";
            if (small && !done && at.Progress.Length > 0 && !brief.Any(char.IsDigit))
                brief += " " + at.Progress;   // ("Seconds swum 12/60")
            var lines = p.Wrap(at.Goal?.Name ?? "", w - 12 * S, UiTextSize.Small);
            if (lines.Count > most || small)
            {
                lines = p.Wrap(brief, w - (small ? 4 : 8) * S, UiTextSize.Small);
                if (lines.Count > most)   // (without its numbers, then cut)
                    lines = p.Wrap(at.Goal?.Brief ?? "", w - (small ? 4 : 8) * S, UiTextSize.Small, most);
            }
            float y = cell.Y + (small ? 1 : 3) * S + (room - lines.Count * line) / 2;
            foreach (var text in lines)
            {
                p.TextCentered(text, cell.X + w / 2, y, UiTheme.Text, UiTextSize.Small);
                y += line;
            }
            if (small)
            {
                if (done) p.Frame(cell, color, Math.Max(1, (int)(2 * S)));
                continue;
            }
            // (its foot says where it stands: to do, so many of them, or done and when)
            var state = new Rectangle(cell.X + (int)(2 * S), (int)(cell.Bottom - foot - 2 * S), cell.Width - (int)(4 * S), (int)foot);
            string said = done ? $"Done {Run.Short(at.At)}" : at.Progress.Length > 0 ? at.Progress : "To do";
            if (done) p.Fill(state, color);
            else Bar(p, state, at);
            float wide = side + 6 * S + p.Measure(said, UiTextSize.Small).X, x = state.X + Math.Max(3 * S, (state.Width - wide) / 2);
            Box(p, x, state.Center.Y, side, done, onGreen: true);
            p.Text(p.Ellipsis(said, state.Right - x - side - 6 * S, UiTextSize.Small), x + side + 6 * S, state.Center.Y - line / 2, done ? UiTheme.Top : UiTheme.Text, UiTextSize.Small);
            if (done)
                p.Frame(cell, color, Math.Max(2, (int)(3 * S)));
        }
    }

    // Those to do first, then those done (without end: the last one first).
    private static void List(UiPainter p, Rectangle area, Quest quest)
    {
        float S = p.S, gap = 8 * S, head = p.LineHeight(UiTextSize.Normal) + 4 * S, y = area.Y;
        var open = quest.Open.ToList();
        var done = quest.Goals.Where(g => g.Reached).OrderBy(g => quest.Kind == QuestKind.Endless ? -g.At : g.At).ToList();
        int heads = (open.Count > 0 ? 1 : 0) + (done.Count > 0 ? 1 : 0), rows = Math.Clamp(open.Count + done.Count, 1, 10);
        var size = rows <= 5 && area.Width > 700 * S ? UiTextSize.Large : UiTextSize.Normal;
        float high = Math.Min(p.LineHeight(size) + 26 * S, (area.Height - heads * (head + gap) + gap) / rows - gap), side = Math.Min(high * 0.55f, p.LineHeight(size) * 0.8f);
        Part(quest.Kind == QuestKind.Endless ? "To do now" : "To do", open, UiTheme.Gold);
        Part("Done", done, UiTheme.Ok);

        void Part(string title, List<GoalRecord> goals, Color color)
        {
            if (goals.Count == 0)
                return;
            p.Text(title, area.X, y, color);
            y += head;
            foreach (var at in goals)
            {
                if (y + high > area.Bottom + 1)
                    return;
                var row = new Rectangle(area.X, (int)y, area.Width, (int)high);
                float text = y + (high - p.LineHeight(size)) / 2, x = row.X + 14 * S + side + 12 * S;
                p.Panel(row, at.Reached ? UiTheme.Ok : null);
                if (at.Reached) p.Fill(row, UiTheme.Ok * 0.22f);
                Box(p, row.X + 14 * S, row.Center.Y, side, at.Reached);
                string right = at.Reached ? Run.Time(at.At) : at.Progress;
                float wide = p.Measure(right, size).X, bar = right.Length > 0 && !at.Reached ? Math.Max(wide + 16 * S, row.Width * 0.22f) : wide;
                if (right.Length > 0 && !at.Reached)
                {
                    var r = new Rectangle((int)(row.Right - 10 * S - bar), (int)(row.Y + high * 0.18f), (int)bar, (int)(high * 0.64f));
                    Bar(p, r, at);
                    p.TextCentered(right, r.Center.X, text, UiTheme.Text, size);
                }
                else
                    p.TextRight(right, row.Right - 14 * S, text, UiTheme.Ok, size);
                p.Text(p.Ellipsis(at.Goal?.Name ?? "", row.Right - x - bar - 26 * S, size), x, text, at.Reached ? UiTheme.Dim : UiTheme.Text, size);
                y += high + gap;
            }
        }
    }
}

/// <summary>The quest as the game begins, and from the mod's page: seen whole, the game waiting.</summary>
internal sealed class QuestScreen : ModHdScreen
{
    private readonly Run _run;
    public QuestScreen(Run run) => _run = run;
    public override bool KeepsSound => true;

    public override void Update(UiInput input)
    {
        if (Age < 0.4 || !(input.Confirm || input.Back || input.Click))
            return;
        Game.Sound.PlayEffect(SoundEffect.MenuClose);
        Close();
    }

    public override void Draw(UiPainter p)
    {
        p.Background();
        float S = p.S, y = 22 * S, W = Math.Min(p.Width - 80 * S, 1100 * S), x = (p.Width - W) / 2;
        p.TextCentered(QuestDrawing.Title(_run.Quest), p.Width / 2f, y, UiTheme.Gold, UiTextSize.Title);
        QuestDrawing.Code(p, _run, x + W, y);
        y += p.LineHeight(UiTextSize.Title) + 2 * S;
        p.TextCentered(p.Ellipsis(QuestDrawing.About(_run.Quest), W, UiTextSize.Normal), p.Width / 2f, y, UiTheme.Text);
        y += p.LineHeight(UiTextSize.Normal) + 2 * S;
        p.TextCentered(QuestDrawing.Count(_run.Quest), p.Width / 2f, y, UiTheme.Gold);
        y += p.LineHeight(UiTextSize.Normal) + 10 * S;
        float foot = p.Height - p.LineHeight(UiTextSize.Small) - 16 * S;
        QuestDrawing.Draw(p, new((int)x, (int)y, (int)W, (int)(foot - 12 * S - y)), _run);
        float key = p.Glyph("Confirm", x, foot) + 7 * S;
        p.Text(_run.Frames < 600 ? "Go! You find it again in the item menu, with L and R" : "Close", x + key, foot, UiTheme.Dim, UiTextSize.Small);
    }
}

/// <summary>The quest in the item menu, a page after the items.</summary>
internal sealed class QuestPage : InventoryPage
{
    private readonly Trial _trial;
    public QuestPage(Trial trial) => _trial = trial;
    public override string Title => "Quest";
    public override bool IsShown => _trial.Playing?.Quest != null;

    public override void Draw(UiPainter p, Rectangle area)
    {
        if (_trial.Playing is not { Quest: { } quest } run)
            return;
        float pad = 10 * p.S, y = area.Y + 6 * p.S;
        string time = quest.Kind == QuestKind.Endless ? $"Time left {Run.Short(quest.Left)}" : Run.Time(run.Frames);
        p.Text(QuestDrawing.Count(quest), area.X + pad, y, UiTheme.Gold);
        p.TextRight(time, area.Right - pad, y, UiTheme.GoldLight);
        y += p.LineHeight(UiTextSize.Normal) + 6 * p.S;
        QuestDrawing.Draw(p, new((int)(area.X + pad), (int)y, (int)(area.Width - 2 * pad), (int)(area.Bottom - y - pad)), run);
    }
}
