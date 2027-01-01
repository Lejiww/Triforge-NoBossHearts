using System.Text.Json;
using System.Text.Json.Nodes;
using Triforge.Api;

namespace HerosTrial;

/// <summary>
/// The tests' switches: --HT_TRIAL=Hardcore or --HT_TRIAL=NoHealing=true,Lives=3 begins every game file with that trial, with no
/// question; --HT_CURSE=Night makes that one fall at once, again and again; --HT_CLOCK=3500 frames
/// are already on its clocks as it begins; --HT_END=400 is Ganon beaten at the
/// 400th frame; --HT_WIN=1500 is a quest whose goals are all reached when it is that old, its page not opened at the start; --HT_LOG=30 writes where the trial stands every 30 frames.
/// Never given in play.
/// </summary>
internal static class Test
{
    public static Challenges Asked
    {
        get
        {
            if (Code is { } code)
                return Codes.Read(code, out var coded, out _) ? coded : null;
            if (Game.Launch.Get("HT_TRIAL") is not { Length: > 0 } asked)
                return null;
            if (Challenges.Modes.FirstOrDefault(m => m.Name.Replace(" ", "") == asked.Replace(" ", "")).Set is { } mode)
                return mode.Copy();
            var set = JsonSerializer.SerializeToNode(new Challenges()).AsObject();
            foreach (var part in asked.Split(','))
                if (part.Split('=') is [var name, var value])
                    set[name] = JsonNode.Parse(value);
            return set.Deserialize<Challenges>();
        }
    }

    public static Curse? Curse => Enum.TryParse<Curse>(Game.Launch.Get("HT_CURSE"), out var c) ? c : null;

    /// <summary>--HT_DAY=2027-01-01: the day whose quest is drawn; --HT_GOALS=bow,zelda: those goals, in place of the draw.</summary>
    public static string Day => Game.Launch.Get("HT_DAY");
    public static string[] Goals => Game.Launch.Get("HT_GOALS")?.Split(',');

    /// <summary>--HT_CODE=XXXX-XXXX: the trial of that code; --HT_DRAW=7: what a quest is drawn with.</summary>
    public static string Code => Game.Launch.Get("HT_CODE");
    public static int Draw => Code is { } code && Codes.Read(code, out _, out int draw) ? draw : Game.Launch.Get("HT_DRAW", Codes.Chance());

    public static int Clock => Game.Launch.Get("HT_CLOCK", 0);

    public static readonly int Win = Game.Launch.Get("HT_WIN", 0);

    private static int s_end = Game.Launch.Get("HT_END", 0);
    public static void Listen() => Game.Events.Input.Read.Subscribe(_ =>
    {
        if (s_end == 0 || --s_end is not (0 or -60))
            return;
        // (then straight to the credits: the Triforce has much to say)
        (Game.Memory.main_module_index, Game.Memory.submodule_index, Game.Memory.subsubmodule_index) = ((byte)(s_end == 0 ? 0x19 : 0x1a), 0, 0);
        s_end = s_end == 0 ? -1 : 0;
    });

    private static readonly int s_every = Game.Launch.Get("HT_LOG", 0);
    private static long s_frame;
    public static void Log(ModContext ctx, Trial trial)
    {
        if (s_every == 0 || ++s_frame % s_every != 0)
            return;
        var link = Game.Link;
        ctx.Log($"at {s_frame}: {Game.World.Module}, foes {string.Join("/", Game.Actors.Enemies.Where(f => f.Kind == ActorKind.Enemy).Select(f => f.Health))}, at {link.X},{link.Y}, health {link.Health}/{link.MaxHealth} +{Game.Memory.link_hearts_filler}, sword {Game.Items[Equipment.Sword].Level} shield {Game.Items[Equipment.Shield].Level} mail {Game.Items[Equipment.Armor].Level}, "
            + string.Concat(Game.Players.Links.Where(_ => Game.Players.Links.Count > 1).Select(p => $"player {p.Number} {(p.IsSpectator ? $"watches {p.Watched?.Number}" : p.IsDown ? "lies" : p.Health)}, "))
            + (trial.Run is not { } r ? "no trial" : $"{r.State}, falls {r.Deaths}, hits {r.Hits}, lost {r.Lost}, enemies {r.Enemies}, bosses {string.Join("/", r.Bosses)}, dungeons {string.Join("/", r.Dungeons.Select(d => $"{d.Name} {d.Clock}{(d.Done ? " done" : "")}"))}, "
                + $"rupees {Game.Link.Rupees} +{r.RupeesFound} -{r.RupeesSpent}, items {r.Items}, potions {r.Potions}, fairies {r.Fairies}, curse {r.Curse} {r.CurseLeft}, states {r.StatesLoaded}, last hurt by {r.Cause} {r.Place}"
                + (r.Quest is not { } q ? "" : $", {q.Kind} {q.Reached}/{q.Goals.Count} lines {q.Made.Count()} left {q.Left}, {string.Join(", ", q.Open.Take(6).Select(g => $"{g.Id} {g.Now}"))}, streak {r.Streak}, chests {r.Chests}")));
    }
}
