using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Presentation.Ui;

namespace HerosTrial;

/// <summary>What the player must know while he plays: the lives left, the clocks that run, the curse on him. Only what this trial has.</summary>
internal sealed class TrialHud
{
    public const string Setting = "Shown";
    private const float Left = 10, Top = 66;   // game pixels: under the magic meter

    private readonly Trial _trial;
    private readonly ClockRules _clock;
    private readonly ModSettings _settings;
    private readonly List<(string Name, string Value, Color Color)> _lines = new();

    public TrialHud(Trial trial, ClockRules clock, ModSettings settings)
    {
        (_trial, _clock, _settings) = (trial, clock, settings);
        Game.Ui.Hud.Add("HerosTrial.Trial", "Hero's Trial", p => { if (!Game.Players.HaveViews) Draw(p, false); });
        Game.Ui.Hud.AddFixed(p => { if (Game.Players.HaveViews) p.Larger(1.4f, () => Draw(p, true)); });
    }

    // brief: in one player's part of the window, where there is little room
    private void Draw(UiPainter p, bool brief)
    {
        if (_trial.Playing is not { } run || !Trial.InPlay || !_settings.Get(Setting, true))
            return;
        if (Game.World.Module == GameModule.Interface && Game.Memory.submodule_index != 2)
            return;   // (the item menu, the maps: it stays over what is said only)
        _lines.Clear();
        if (run.Challenges.Lives > 0)
            _lines.Add(("Lives", run.LivesLeft.ToString(), run.LivesLeft == 1 ? UiTheme.Bad : UiTheme.Text));
        if (run.Places > 0 && Game.Players.Links.Count > 1)
            _lines.Add(("Still standing", $"{Game.Players.Links.Count(l => !l.IsDown)}/{Game.Players.Links.Count}", UiTheme.Text));
        if (_clock.GameLeft is { } game)
            _lines.Add(("Time left", Run.Short(game), game < (run.Quest == null ? 600 : 120) * 60 ? UiTheme.Bad : UiTheme.Text));
        if (run.Quest is { } quest)
        {
            if (quest.Kind != QuestKind.Endless)
                _lines.Add(("Time", Run.Time(run.Frames), UiTheme.GoldLight));
            if (quest.Kind == QuestKind.Bingo)
                _lines.Add(("Lines", $"{quest.Made.Count()}/{quest.Lines}", UiTheme.GoldLight));
            if (quest.Kind == QuestKind.Endless || quest.Goals.Count > 5 || brief)
                _lines.Add(("Goals", quest.Kind == QuestKind.Endless ? quest.Reached.ToString() : $"{quest.Reached}/{quest.Goals.Count}", UiTheme.GoldLight));
            if (quest.Kind != QuestKind.Bingo && !brief)
                foreach (var goal in (quest.Kind == QuestKind.Goals && quest.Goals.Count <= 5 ? quest.Goals : quest.Open).Take(5))
                    _lines.Add((goal.Goal?.Brief ?? "", goal.Reached ? Run.Short(goal.At) : goal.Progress, goal.Reached ? UiTheme.Ok : UiTheme.Text));
        }
        if (_clock.DungeonLeft is { } dungeon)
            _lines.Add(("Dungeon", Run.Short(dungeon), dungeon < 60 * 60 ? UiTheme.Bad : UiTheme.Text));
        if (run.CurseLeft > 0)
            _lines.Add((Curses.NameOf(run.Curse), $"{run.CurseLeft / 60 + 1}", UiTheme.Bad));
        if (_lines.Count == 0)
            return;
        const UiTextSize size = UiTextSize.Small;
        float pad = 8 * p.S, h = p.LineHeight(size), gap = 14 * p.S;
        float w = _lines.Max(l => p.Measure(l.Name, size).X + gap + p.Measure(l.Value, size).X);
        float tall = h * _lines.Count + pad;
        // Under the magic meter, wherever it shows (the HUD spread over a wide screen, moved by the player); over it when it is at the bottom.
        var at = p.GamePoint(Left, Game.Ui.Hud.Under(Top));
        if (Game.Ui.Hud.PlaceOf(HudPart.MagicMeter) is { Height: > 0 } meter)
        {
            at = p.GamePoint(meter.X, meter.Bottom + 4);
            if (at.Y + tall > p.GameView.Bottom)
                at.Y = p.GamePoint(0, meter.Y - 4).Y - tall;
        }
        float x = Math.Clamp(at.X, p.GameView.X + 8 * p.S, Math.Max(p.GameView.X + 8 * p.S, p.GameView.Right - 8 * p.S - w - 2 * pad)), y = at.Y;
        p.Round(new((int)x, (int)y, (int)(w + 2 * pad), (int)tall), Color.Black * 0.55f, 6 * p.S);
        y += pad / 2;
        foreach (var (name, value, color) in _lines)
        {
            p.Text(name, x + pad, y, UiTheme.Section, size);
            p.TextRight(value, x + pad + w, y, color, size);
            y += h;
        }
    }
}
