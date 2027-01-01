using Triforge.Api;

namespace HerosTrial;

/// <summary>
/// Several players in one trial. Its lives are everybody's: one who gets up again costs one, and with the last one nobody gets up any more: who
/// falls then watches the others, until the end of the trial or until nobody stands. Leaving and coming back gives nothing: neither a
/// place nor a heart.
/// </summary>
internal sealed class Team
{
    private const int OfFairy = 56, NewHearts = 24;

    private readonly Trial _trial;
    private readonly Dictionary<PlayerColor, int> _stood = new();   // those who stood at the last frame, with their health
    private bool _takenUp;

    public Team(Trial trial)
    {
        _trial = trial;
        Game.Events.Player.GettingUp.Subscribe(GettingUp, HandlerOrder.Last);
    }

    /// <summary>Another game file, or another moment of it: what was lost stays lost.</summary>
    public void TakenUp()
    {
        _stood.Clear();
        _takenUp = _trial.IsOwn;
        Game.Players.StayTogether = _trial.Playing != null;   // (one trial, one count: nobody goes their own way on another device)
    }

    private static string NameOf(LinkPlayer p) => p.Name is { Length: > 0 } name ? name : $"Player {p.Number}";

    // ---- one of them gets up, or comes in ---------------------------------------------------------------------------
    private void GettingUp(GettingUpArgs e)
    {
        if (!_trial.Counts || e.StaysOut)
            return;
        var run = _trial.Playing;
        if (e.IsNew)
            ComesIn(run, e);
        else if (run.Challenges.Lives > 0 && !run.Challenges.FairiesGone && Game.Items.Bottles.FirstOrDefault(b => b.Content == BottleContent.Fairy) is { } bottle)
        {
            (bottle.Content, e.Health) = (BottleContent.Empty, OfFairy);   // (as she does for one who plays alone)
            Notice.Say($"A fairy helps {NameOf(e.Player)} up", "No life is lost.", "team");
        }
        else if (Pays(run, e.Player.Color))
        {
            if (run.Challenges.Lives > 0)
                Notice.Say($"{NameOf(e.Player)} gets up", run.LivesLeft == 1 ? "One life is left: who falls now is out." : $"{run.LivesLeft} lives are left.", "team");
        }
        else
        {
            e.StaysOut = true;
            Notice.Say($"{NameOf(e.Player)} is out", "No life is left for them: they watch the others.", "team");
        }
        run.Lying.Remove(e.Player.Color);
        _trial.Save();
    }

    // One fell for good or for a while: with a life, for a while.
    private static bool Pays(Run run, PlayerColor who)
    {
        if (run.Challenges.Lives == 0 || run.LivesLeft > 1)
        {
            run.Deaths++;
            return true;
        }
        if (!run.Out.Contains(who))
            run.Out.Add(who);
        run.Places = Math.Max(1, (run.Health > 0 ? 1 : 0) + run.Others.Count);   // (as many as stood)
        return false;
    }

    private static void ComesIn(Run run, GettingUpArgs e)
    {
        if (run.Places > 0 && Standing(e.Player) >= run.Places)
        {
            // The one who keeps this player's place, in a game taken up again without them: it is theirs again.
            var keeper = run.Out.Contains(e.Player.Color) ? null : Game.Players.Links.FirstOrDefault(p => p != e.Player && !p.IsDown && run.Out.Contains(p.Color));
            if (keeper == null)
            {
                e.StaysOut = true;
                return;
            }
            e.Health = keeper.Health;
            keeper.Watch();
            return;
        }
        if (!run.Challenges.NoHealing)
            return;
        // what one who left had; somebody new: the game's three hearts
        int had = run.Gone.Count > 0 ? run.Gone.Min() : NewHearts;
        run.Gone.Remove(had);
        e.Health = Math.Min(e.Health, had);
    }

    private static int Standing(LinkPlayer but = null) => Game.Players.Links.Count(p => p != but && !p.IsDown);

    // ---- each frame -------------------------------------------------------------------------------------------------
    public void Frame()
    {
        if (!_trial.Counts || !Game.World.IsPlaying)
            return;
        var run = _trial.Playing;
        var links = Game.Players.Links;
        if (_takenUp)
            TakesUp(run);
        _takenUp = false;

        // somebody left: what they had waits for them
        foreach (var (who, health) in _stood)
            if (run.Challenges.NoHealing && links.All(p => p.Color != who) && run.Others.Count + 1 > Standing())
                run.Gone.Add(health);
        foreach (var who in run.Lying.Where(c => !links.Any(p => p.Color == c && p.IsDown)).ToArray())
        {   // (left while lying there; or up already, in the place of the last one who stood and left)
            Pays(run, who);
            run.Lying.Remove(who);
        }
        // more stand than were left: an earlier moment of the game, or all of them up again
        while (run.Places > 0 && Standing() > run.Places)
        {
            var one = links.Where(p => !p.IsDown).OrderBy(p => run.Out.Contains(p.Color)).ThenBy(p => p.Number).Last();
            one.Watch();
            if (!one.IsSpectator)
                break;
        }

        _stood.Clear();
        foreach (var p in links)
            if (!p.IsDown)
                _stood[p.Color] = p.Health;
        run.Health = Game.Link.Health;
        run.Others = links.Where(p => !p.IsDown && !p.IsCurrent).Select(p => p.Health).ToList();
        var lying = links.Where(p => p.IsDown && !p.IsSpectator).Select(p => p.Color).ToList();
        if (lying.Count == run.Lying.Count)
            return;
        run.Lying = lying;
        _trial.Save();   // (the program closed now: they fell all the same)
    }

    // No more hearts than they had, whoever is there of them, and those who lay there have paid.
    private static void TakesUp(Run run)
    {
        foreach (var who in run.Lying.Where(c => !Game.Players.Links.Any(p => p.Color == c && p.IsDown)).ToArray())
        {
            Pays(run, who);
            run.Lying.Remove(who);
        }
        var others = new List<int>(run.Others);
        foreach (var p in Game.Players.Links.Where(p => !p.IsDown))
        {
            int had = run.Health;
            if (!p.IsCurrent || had == 0 && run.Out.Contains(p.Color))   // (who is out keeps the place of one who is not there yet)
            {
                if (others.Count == 0)
                    continue;
                had = others[0];
                others.RemoveAt(0);
            }
            if (run.Challenges.NoHealing && had > 0 && p.Health > had)
                p.Do(link => link.Health = had);
        }
        if (run.Challenges.NoHealing)
            run.Gone.AddRange(others);
    }
}
