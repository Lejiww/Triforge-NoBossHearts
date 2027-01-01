using Triforge.Api;
using Triforge.Presentation.Ui;
using Microsoft.Xna.Framework;

namespace HerosTrial;

/// <summary>What falls on Link for a while.</summary>
public enum Curse { None, HeavyFeet, Fragile, SwiftFoes, Night, Mirrored, TiedHands, Blunt }

/// <summary>
/// The curses: one drawn at random every few minutes, for three quarters of a minute. None takes anything away for good.
/// </summary>
internal sealed class Curses
{
    private const int Lasts = 45 * 60, Quick = 150;

    private static readonly Dictionary<Curse, (string Name, string About)> s_names = new()
    {
        [Curse.HeavyFeet] = ("Heavy feet", "Link walks slowly."),
        [Curse.Fragile] = ("Thin skin", "Every hit hurts twice as much."),
        [Curse.SwiftFoes] = ("Swift foes", "The enemies move half as fast again."),
        [Curse.Night] = ("Nightfall", "He only sees what is near him."),
        [Curse.Mirrored] = ("Mirrored steps", "Left is right, up is down."),
        [Curse.TiedHands] = ("Tied hands", "The item buttons do nothing."),
        [Curse.Blunt] = ("Dull blade", "The sword wounds no enemy."),
    };
    public static string NameOf(Curse c) => s_names.TryGetValue(c, out var n) ? n.Name : "";

    private readonly Trial _trial;
    private readonly HashSet<Curse> _set = new();                 // those whose effects are on now
    private float? _walking;
    private readonly Dictionary<SpriteId, int> _speeds = new();   // the enemies' own, while they are swift

    public Curses(Trial trial)
    {
        _trial = trial;
        Game.Events.Input.Read.Subscribe(Turn, HandlerOrder.Last);
        Game.Events.Input.ReadOther.Subscribe(Turn, HandlerOrder.Last);
        Game.Events.Player.ItemUsing.Subscribe(e => { if (On(Curse.TiedHands)) e.Cancel = true; });
        Game.Ui.Hud.AddUnder(Darken);
    }

    /// <summary>It is on Link now: for a while, or for the whole game.</summary>
    public bool On(Curse c) => _trial.Playing is { CurseLeft: > 0 } run && run.Curse == c || _trial.Rules.Forever == c;

    public void Frame()
    {
        // (only while he walks around: none is lost in a text, none falls in a scene)
        if (_trial.Playing is { Challenges.Curses: > 0 } run && _trial.Counts && Game.World.IsPlaying)
        {
            if (Test.Curse != null && run.CurseIn > 120)
                run.CurseIn = 120;
            if (run.CurseLeft > 0)
                run.CurseLeft--;
            else if (--run.CurseIn <= 0)
                Fall(run);
        }
        Apply();
    }

    private static void Fall(Run run)
    {
        var rules = run.Challenges;
        var all = s_names.Keys.Where(c => c != run.Curse && c != rules.Forever && !(c == Curse.Fragile && rules.OneHit) && !(c == Curse.Blunt && rules.BluntSword)).ToArray();
        run.Curse = Test.Curse ?? Game.Random.Pick(all);
        (run.CurseLeft, run.CurseIn) = (Lasts, rules.Curses * 3600 - Lasts);
        run.CursesBorne++;
        Game.Sound.PlayEffect(SoundEffect.Thunder);
        var (name, about) = s_names[run.Curse];
        Notice.Say(name, about, "curse");
    }

    /// <summary>The effects of the one that is on, and the game's own back when it goes.</summary>
    public void Apply()
    {
        if (Turned(Curse.HeavyFeet, out bool on))
        {
            if (on)
                _walking = Game.Link.Speeds.Walking;
            Game.Link.Speeds.Walking = on ? (_walking ?? 1.5f) * 2 / 3 : _walking;
        }
        if (!Turned(Curse.SwiftFoes, out on))
            return;
        foreach (var (id, speed) in _speeds)
            Game.Sprites[id].Speed = speed;
        _speeds.Clear();
        if (on)
            foreach (var type in Game.Enemies)
            {
                _speeds[type.Id] = type.Speed;
                type.Speed = Math.Min(255, type.Speed * Quick / 100);
            }
    }

    private bool Turned(Curse c, out bool on)
    {
        on = On(c);
        return on ? _set.Add(c) : _set.Remove(c);
    }

    private void Turn(InputArgs e)
    {
        if (!On(Curse.Mirrored) || !Game.World.IsPlaying)
            return;
        const Buttons ways = Buttons.Up | Buttons.Down | Buttons.Left | Buttons.Right;
        var held = e.Held & ~ways;
        if ((e.Held & Buttons.Up) != 0) held |= Buttons.Down;
        if ((e.Held & Buttons.Down) != 0) held |= Buttons.Up;
        if ((e.Held & Buttons.Left) != 0) held |= Buttons.Right;
        if ((e.Held & Buttons.Right) != 0) held |= Buttons.Left;
        e.Held = held;
    }

    // ---- nightfall --------------------------------------------------------------------------------------------------
    private const int Wide = 64, High = 36;
    private readonly Color[] _night = new Color[Wide * High];
    private readonly List<Vector2> _lights = new();   // around each player

    private void Darken(UiPainter p)
    {
        if (!On(Curse.Night) || Game.World.Module is not (GameModule.Dungeon or GameModule.Overworld or GameModule.OverworldSpecial or GameModule.Interface))
            return;
        // (it comes and goes in a second, but the one that never lifts)
        float depth = 0.96f;
        if (_trial.Rules.Forever != Curse.Night && _trial.Playing is { } run)
            depth *= Math.Min(1, Math.Min(run.CurseLeft, Lasts - run.CurseLeft) / 60f);
        var view = p.GameView;
        _lights.Clear();
        foreach (var player in Game.Players.Links.Where(p => !p.IsSpectator))
        {
            var (atX, atY) = player.IsCurrent ? Game.Link.ShownAt : (player.X, player.Y);
            _lights.Add(Game.World.PointOn(p, atX + 8, atY + 12));
        }
        float near = 44 * p.GameScale, far = 84 * p.GameScale;
        for (int y = 0; y < High; y++)
            for (int x = 0; x < Wide; x++)
            {
                var at = new Vector2(view.X + (x + 0.5f) * view.Width / Wide, view.Y + (y + 0.5f) * view.Height / High);
                float from = float.MaxValue;
                foreach (var light in _lights)
                    from = Math.Min(from, Vector2.Distance(at, light));
                float t = Math.Clamp((from - near) / (far - near), 0, 1);
                _night[y * Wide + x] = Color.Black * (depth * t * t * (3 - 2 * t));
            }
        p.Veil(Wide, High, _night, view);
    }
}

/// <summary>The small cards of the trial.</summary>
internal static class Notice
{
    public static void Say(string title, string about, string key)
    {
        if (Game.Ui.Notifications.Find("HerosTrial." + key) is { } shown)
            shown.Bump();
        else
            Game.Ui.Notifications.Show(null, 0, title, about, key: "HerosTrial." + key);
    }
}
