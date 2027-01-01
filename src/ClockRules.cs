using Triforge.Api;

namespace HerosTrial;

/// <summary>
/// The time: the whole game's, past which the trial is lost, and each dungeon's, past which Link falls. A dungeon's clock goes
/// on where it was when he comes back, and starts again once he has fallen: what he opened stays open, so it can always be done.
/// </summary>
internal sealed class ClockRules
{
    private readonly Trial _trial;
    private readonly FightRules _fights;

    public ClockRules(Trial trial, FightRules fights)
    {
        (_trial, _fights) = (trial, fights);
        Game.Events.Bosses.Defeated.Subscribe(e => { if (_trial.Counts && e.Dungeon != null) Finished(e.Dungeon, e.Id); });
        Game.Events.Player.Reviving.Subscribe(e => { if (Here(out var at) && IsOver(at)) e.Cancel = true; });
        _trial.Fell += () => { if (Here(out var at)) at.Clock = 0; };
    }

    /// <summary>The dungeon Link is in, when it is one that ends with a boss.</summary>
    public bool Here(out DungeonRecord at)
    {
        at = null;
        if (_trial.Playing is not { } run || Game.World.CurrentDungeon is not { } dungeon || !Bosses.Ends(dungeon.Id))
            return false;
        at = run.Dungeons.Find(d => d.Name == dungeon.Name);
        if (at == null)
            run.Dungeons.Add(at = new() { Name = dungeon.Name, Clock = Test.Clock });
        return true;
    }

    private void Finished(Dungeon dungeon, BossId boss)
    {
        if (!Bosses.Ends(dungeon.Id) || !Here(out var at) || at.Done)
            return;
        if (dungeon.Id == DungeonId.GanonsTower && boss != BossId.Agahnim)
            return;   // (it has the bosses of other dungeons again, on the way up)
        at.Done = true;
        _trial.Touch();
    }

    private bool IsOver(DungeonRecord at) => !at.Done && _trial.Rules.DungeonLimit > 0 && at.Clock >= _trial.Rules.DungeonLimit * 3600L;

    /// <summary>The frames left for the game and for the dungeon Link is in; null: no such clock runs.</summary>
    public long? GameLeft => _trial.Playing is { } run && run.Quest is { Kind: QuestKind.Endless } endless ? Math.Max(0, endless.Left)
        : _trial.Playing is { Challenges.Limit: > 0 } timed ? Math.Max(0, timed.Challenges.Limit * 3600L - timed.Frames) : null;
    public long? DungeonLeft => _trial.Rules.DungeonLimit > 0 && Here(out var at) && !at.Done ? Math.Max(0, _trial.Rules.DungeonLimit * 3600L - at.Clock) : null;

    // Half a heart goes by itself, never the last one.
    private void Ebb(Run run)
    {
        if (run.EbbIn <= 0)
            run.EbbIn = run.Challenges.Ebb * 3600;
        if (--run.EbbIn > 0)
            return;
        foreach (var player in Game.Players.Links)
            player.Do(link => { if (link.Health > 8) link.Health -= 4; });
        Game.Sound.PlayEffect(SoundEffect.MagicDrain);
    }

    public void Frame()
    {
        if (!_trial.Counts)
            return;
        bool walks = Game.World.IsPlaying;
        if (walks && _trial.Rules.Ebb > 0)
            Ebb(_trial.Playing);
        if (Here(out var at))
        {
            at.Frames++;
            if (!at.Done)
                at.Clock++;
            if (walks && IsOver(at) && Game.Link.Health > 0)
            {
                foreach (var player in Game.Players.Links.Where(p => !p.IsDown))
                {
                    _fights.Striker = "the clock";
                    player.Do(link => link.Kill());
                }
                return;
            }
        }
        if (walks && _trial.Playing.Quest?.Kind != QuestKind.Endless && GameLeft == 0)
        {
            _trial.Playing.Place = Places.Here();
            _trial.Lose("the clock");
        }
    }
}
