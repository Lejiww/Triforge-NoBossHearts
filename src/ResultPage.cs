using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Presentation.Ui;

namespace HerosTrial;

/// <summary>
/// A trial's figures: won or lost, to what and where, the time, the score, all that was counted, each dungeon, the
/// challenges. By itself at a trial's end and when a locked game file is started; from the mod's page for the past ones
/// (left and right go from one to the next).
/// </summary>
internal sealed class ResultPage : ModHdScreen
{
    private readonly IReadOnlyList<Run> _runs;
    private int _at;
    private int _first, _most;   // the lines gone up in the columns too long, and how many may

    private readonly IReadOnlyList<Run> _history;

    public ResultPage(IReadOnlyList<Run> runs, int at = 0, IReadOnlyList<Run> history = null) => (_runs, _at, _history) = (runs, at, history ?? runs);

    /// <summary>What closing it does.</summary>
    public Action Left { get; init; }
    public bool KeepsMusic { get; init; }
    /// <summary>For those who play in this game from another device: they read it as long as they like, and leave with the one whose game it is.</summary>
    public bool ForGuests { get; init; }
    public override bool OpensInReplays => ForGuests;
    public override bool KeepsSound => KeepsMusic;

    public override void Update(UiInput input)
    {
        if (Age < 0.5)
            return;   // (not the press that was for the fight)
        if (input.Left && _at > 0) Go(-1);
        else if (input.Right && _at < _runs.Count - 1) Go(1);
        else if (input.Down && _first < _most) { _first++; Game.Sound.PlayEffect(SoundEffect.MenuCursor); }
        else if (input.Up && _first > 0) { _first--; Game.Sound.PlayEffect(SoundEffect.MenuCursor); }
        else if (input.Confirm || input.Back || input.Click)
        {
            Game.Sound.PlayEffect(SoundEffect.MenuClose);
            Close();
        }
    }

    private void Go(int by)
    {
        _at += by;
        _first = 0;
        Game.Sound.PlayEffect(SoundEffect.MenuCursor);
    }

    public override void OnClose() => Left?.Invoke();

    public override void Draw(UiPainter p)
    {
        var run = _runs[_at];
        float S = p.S, M = 40 * S, W = p.Width - 2 * M;
        p.Background();
        bool won = run.State == RunState.Won, lost = run.State == RunState.Lost;

        // ---- how it ended
        float y = 22 * S;
        string title = run.Quest is not { } quest ? null : quest.Kind == QuestKind.Endless && lost ? quest.Reached == 0 ? "No goal reached" : quest.Reached == 1 ? "One goal reached" : $"{quest.Reached} goals reached" : won ? quest.Kind == QuestKind.Bingo ? "Bingo!" : "Quest done" : null;
        p.TextCentered(title ?? (won ? "Trial won" : lost ? "Trial lost" : "Trial in progress"), p.Width / 2f, y, lost && title == null ? UiTheme.Bad : UiTheme.Gold, UiTextSize.Title);
        QuestDrawing.Code(p, run, M + W, y);
        y += p.LineHeight(UiTextSize.Title) + 2 * S;
        string how = lost ? $"Lost to {run.Cause}, {run.Place}" : won ? "Ganon is beaten, and every challenge was held to the end" : "The challenges hold until the end of the game";
        if (run.Quest != null && !lost)
            how = won ? run.Quest.Kind == QuestKind.Bingo ? "The card is won" : run.Quest.Goals.Count == 1 ? "What it asked for is done" : "All that it asked for is done" : QuestDrawing.About(run.Quest);
        if (!string.IsNullOrEmpty(run.Hero))
            how = $"{run.Hero}. {how}";
        p.TextCentered(p.Ellipsis(how, W, UiTextSize.Normal), p.Width / 2f, y, UiTheme.Text);
        y += p.LineHeight(UiTextSize.Normal) + 12 * S;

        // ---- what counts most
        float gap = 14 * S, box = (W - 2 * gap) / 3, high = p.LineHeight(UiTextSize.Large) + p.LineHeight(UiTextSize.Small) + 18 * S;
        Big(p, new(M, y), box, high, Run.Time(run.Frames), Best(run));
        Big(p, new(M + box + gap, y), box, high, run.Score.ToString("N0", System.Globalization.CultureInfo.InvariantCulture), "Score");
        Big(p, new(M + 2 * (box + gap), y), box, high, $"Level {run.Challenges.Level}", run.Challenges.Mode);
        y += high + 14 * S;

        // ---- the rest, in columns
        float foot = p.Height - p.LineHeight(UiTextSize.Small) - 16 * S, room = foot - 12 * S - y;
        float wide = (W - 3 * gap) / 4;
        _most = 0;
        Column(p, "The game", M, y, wide, room, Counted(run));
        Column(p, run.Quest != null ? "Quest" : "Dungeons", M + wide + gap, y, wide, room, run.Quest != null ? Goals(run.Quest) : Dungeons(run));
        Column(p, "Challenges", M + 2 * (wide + gap), y, wide, room, run.Challenges.On().Select(c => (c.Name, "+" + c.Points, UiTheme.Text)).ToList());
        Column(p, "Mods", M + 3 * (wide + gap), y, wide, room, Mods(run));

        float x = M;
        void Key(string action, string what) => x += p.Glyph(action, x, foot) + 7 * S + p.Text(what, x + p.Glyph(action, x, foot, false) + 7 * S, foot, UiTheme.Dim, UiTextSize.Small) + 22 * S;
        Key("Confirm", Left != null ? "Back to the title" : "Close");
        if (_runs.Count > 1)
            Key("LeftRight", $"Another trial ({_at + 1} of {_runs.Count})");
        if (_most > 0)
            Key("UpDown", "More lines");
        if (!run.Clean)
            p.TextRight(Marks(run), M + W, foot, UiTheme.Bad, UiTextSize.Small);
    }

    // A quest done: against the best time of the same kind of quest.
    private string Best(Run run)
    {
        if (run.Quest == null || run.State != RunState.Won)
            return "Time played";
        var others = _history.Where(o => o.Id != run.Id && o.State == RunState.Won && o.Clean && o.Races(run)).Select(o => o.Frames).ToList();
        return others.Count == 0 ? "Your first time" : others.Min() > run.Frames ? $"Your best time! It was {Run.Time(others.Min())}" : $"Your best time is {Run.Time(others.Min())}";
    }

    private static List<(string, string, Color)> Goals(Quest quest)
    {
        var rows = quest.Goals.Where(g => g.Reached).OrderBy(g => g.At).Select(g => (g.Goal?.Brief ?? "", Run.Short(g.At), UiTheme.Ok)).ToList();
        rows.AddRange(quest.Open.Take(quest.Kind == QuestKind.Bingo ? 0 : 5).Select(g => (g.Goal?.Brief ?? "", g.Progress.Length > 0 ? g.Progress : "not yet", UiTheme.Dim)));
        if (quest.Kind == QuestKind.Bingo)
            rows.Insert(0, ("Lines", $"{quest.Made.Count()} of {quest.Lines}", UiTheme.Text));
        return rows;
    }

    private static string Marks(Run run)
    {
        string Times(int n, string one, string many) => n == 0 ? null : n == 1 ? one : string.Format(many, n);
        string all = string.Join(", ", new[] { Times(run.StatesLoaded, "A save state was loaded", "{0} save states were loaded"), Times(run.Rewinds, "the game went back once", "the game went back {0} times"),
            run.Copied ? "played from a copy of its game file" : null, run.PlayedWithout ? "played with the mod off" : null, run.Altered ? "figures changed by hand" : null }.Where(t => t != null));
        return all.Length == 0 ? all : char.ToUpperInvariant(all[0]) + all[1..];
    }

    private static List<(string, string, Color)> Counted(Run run)
    {
        var rows = new List<(string, string, Color)>();
        void Add(string name, object value) => rows.Add((name, value.ToString(), UiTheme.Text));
        Add("Falls", run.Challenges.Lives > 0 ? $"{run.Deaths} of {run.Challenges.Lives}" : run.Deaths);
        Add("Hits taken", run.Hits);
        Add("Hearts lost", (run.Lost / 8.0).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture));
        Add("Pits fallen in", run.Pits);
        Add("Enemies beaten", run.Enemies);
        Add("In a row, unhurt", run.BestStreak);
        Add("Bosses beaten", run.Bosses.Count);
        Add("Chests opened", run.Chests);
        Add("Items used", run.Items);
        Add("Potions drunk", run.Potions);
        Add("Fairies let out", run.Fairies);
        Add("Rupees found", run.RupeesFound);
        Add("Rupees spent", run.RupeesSpent);
        if (run.Challenges.Curses > 0)
            Add("Curses borne", run.CursesBorne);
        return rows;
    }

    private static List<(string, string, Color)> Dungeons(Run run)
    {
        var rows = run.Dungeons.Select(d => (d.Name, Run.Short(d.Frames), d.Done ? UiTheme.Ok : UiTheme.Dim)).ToList();
        rows.Insert(0, ("Finished", $"{run.DungeonsDone} of {Bosses.Dungeons}", UiTheme.Text));
        return rows;
    }

    // What it was begun with, and what was not the same any more one day.
    private static List<(string, string, Color)> Mods(Run run)
    {
        var rows = new List<(string, string, Color)>();
        if (run.With is not { } with)
            return rows;
        rows.Add(("Print", with.Print, UiTheme.Gold));
        rows.AddRange(run.Changes.Select(c => (c, "", UiTheme.Bad)));
        rows.Add(("Triforge", with.Triforge, UiTheme.Dim));
        rows.AddRange(with.Mods.Select(m => (m.Name, m.Version, UiTheme.Dim)));
        return rows;
    }

    private static void Big(UiPainter p, Vector2 at, float w, float h, string value, string name)
    {
        p.Panel(new((int)at.X, (int)at.Y, (int)w, (int)h));
        p.TextCentered(value, at.X + w / 2, at.Y + 6 * p.S, UiTheme.GoldLight, UiTextSize.Large);
        p.TextCentered(p.Ellipsis(name, w - 16 * p.S, UiTextSize.Small), at.X + w / 2, at.Y + 8 * p.S + p.LineHeight(UiTextSize.Large), UiTheme.Section, UiTextSize.Small);
    }

    // As many lines as there are, a little smaller when they would not fit, and those past the bottom by going down.
    private void Column(UiPainter p, string title, float x, float y, float w, float h, List<(string Name, string Value, Color Color)> rows)
    {
        p.Panel(new((int)x, (int)y, (int)w, (int)h));
        float pad = 14 * p.S, head = p.LineHeight(UiTextSize.Normal) + 8 * p.S;
        p.Text(title, x + pad, y + 8 * p.S, UiTheme.Gold);
        y += 8 * p.S + head;
        float line = p.LineHeight(UiTextSize.Normal) + 2 * p.S, zoom = Math.Clamp((h - head - 18 * p.S) / Math.Max(1, rows.Count) / line, 0.75f, 1);
        int fit = Math.Max(1, (int)((h - head - 18 * p.S) / (line * zoom) + 0.01f));
        _most = Math.Max(_most, rows.Count - fit);
        int first = Math.Clamp(_first, 0, Math.Max(0, rows.Count - fit));
        if (rows.Count > fit)
            p.TextRight($"{first + 1}-{first + fit} / {rows.Count}", x + w - pad, y - head + 2 * p.S, UiTheme.Dim, UiTextSize.Small);
        foreach (var (name, value, color) in rows.Skip(first).Take(fit))
        {
            float right = p.Measure(value, UiTextSize.Normal).X * zoom, left = w - 2 * pad - right - 10 * p.S;
            float small = Math.Min(zoom, left / Math.Max(1, p.Measure(name, UiTextSize.Normal).X));
            p.Text(name, x + pad, y, UiTheme.Text, UiTextSize.Normal, small);
            p.Text(value, x + w - pad - right, y, color, UiTextSize.Normal, zoom);
            y += line * zoom;
        }
    }
}
