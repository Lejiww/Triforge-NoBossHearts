using Triforge.Api;

namespace HerosTrial;

/// <summary>
/// The fights: how hard Link is hurt, what his sword is worth, the shield and the mails taken from him; and what is counted
/// of them.
/// </summary>
internal sealed class FightRules
{
    private const int Everything = 160;   // twenty hearts: all that he can have

    private readonly Trial _trial;
    private readonly Func<Curse, bool> _cursed;
    private bool _hammerForGanon;

    /// <summary>What strikes him next when it is the trial itself (the clock), for the figures.</summary>
    public string Striker { get; set; }

    public FightRules(Trial trial, Func<Curse, bool> cursed)
    {
        (_trial, _cursed) = (trial, cursed);
        Game.Events.Player.Damaging.Subscribe(Hurting, HandlerOrder.Last);
        Game.Events.Player.FallHurting.Subscribe(Falling, HandlerOrder.Last);
        Game.Events.Sprites.Damaging.Subscribe(Striking, HandlerOrder.Last);
        Game.Events.Sprites.Died.Subscribe(e =>
        {
            if (!_trial.Counts || e.Sprite.Kind != ActorKind.Enemy)
                return;
            var run = _trial.Playing;
            run.Enemies++;
            run.BestStreak = Math.Max(run.BestStreak, ++run.Streak);
        });
        Game.Events.Bosses.Defeated.Subscribe(e => Beaten(e.Type.Name, e.Dungeon));
    }

    private Challenges Rules => _trial.Rules;

    // (never more than he has: the game takes it from a byte, and more than that would give him hearts)
    private int Worse(int amount, bool fatal) => Math.Min(Rules.OneHit || fatal ? Everything : amount * Math.Max(1, Rules.Damage) * (_cursed(Curse.Fragile) ? 2 : 1), Math.Max(1, Game.Link.Health));

    private void Hurting(DamageArgs e)
    {
        if (e.Cancel || e.Amount <= 0)
            return;
        e.Amount = Worse(e.Amount, Rules.PerfectBosses && Game.Actors.Enemies.Any(f => f is Boss));
        Note(Striker ?? (e.Attacker is { } by ? by.Name : "a trap"), e.Amount);
        Striker = null;
    }

    private void Falling(FallArgs e)
    {
        if (e.Amount <= 0)
            return;
        e.Amount = Worse(e.Amount, Rules.DeadlyPits);
        if (_trial.Counts)
            _trial.Playing.Pits++;
        Note("a fall", e.Amount);
    }

    private void Note(string by, int amount)
    {
        if (!_trial.Counts)
            return;
        var run = _trial.Playing;
        run.Hits++;
        (run.Streak, run.Unhurt) = (0, 0);
        int paid = Math.Min(Rules.Toll, Game.Link.Rupees);
        if (paid > 0)
        {
            Game.Link.Rupees -= paid;
            run.RupeesSpent -= paid;   // (lost, not spent: the game's own count of it comes after)
        }
        run.Lost += Math.Min(amount, Game.Link.Health);
        (run.Cause, run.Place) = (by, Places.Here());
        _trial.Touch();
    }

    private void Beaten(string boss, Dungeon dungeon)
    {
        if (!_trial.Counts)
            return;
        var run = _trial.Playing;
        string name = dungeon == null ? boss : $"{boss} ({dungeon.Name})";
        if (!run.Bosses.Contains(name))
            run.Bosses.Add(name);
        _trial.Touch();
    }

    // ---- Link's blows -----------------------------------------------------------------------------------------------
    private void Striking(DamageArgs e)
    {
        if (e.Cancel || e.Amount <= 0 || e.Sprite == null)
            return;
        if (e.BySword && (Rules.BluntSword || _cursed(Curse.Blunt)) && !NeedsSword(e.Sprite.GameType))
        {
            e.Cancel = true;
            return;
        }
        // The sword and the hammer only: what costs magic or arrows does what it did, or some bosses could not be beaten
        // with all that Link can carry.
        if (Rules.ToughEnemies && (e.BySword || e.ByHammer))
            e.Amount = (e.Amount + 1) / 2;
    }

    // Where the game gives nothing else in time: until Zelda is safe, against Moldorm (the hammer comes later) and Agahnim.
    private static bool NeedsSword(SpriteId foe) =>
        Game.Story.Progress < StoryProgress.ZeldaRescued || foe is SpriteId.Moldorm or SpriteId.Agahnim or SpriteId.AgahnimBalls;

    // ---- what he wears ----------------------------------------------------------------------------------------------
    /// <summary>The rules are those of another game now.</summary>
    public void Apply()
    {
        // Ganon feels the hammer in place of the blunt sword; his last form wants the silver arrows, as always.
        if (Rules.BluntSword == _hammerForGanon)
            return;
        _hammerForGanon = Rules.BluntSword;
        Game.Rules.NoSword.HammerHurtsGanon = _hammerForGanon;
    }

    public void Frame()
    {
        if (!Game.World.IsPlaying || _trial.Playing == null)
            return;
        if (Rules.NoShield && Game.Items[Equipment.Shield] is { Level: > 0 } shield)
            shield.Level = 0;
        if (Rules.NoMail && Game.Items[Equipment.Armor] is { Level: > 0 } mail)
            mail.Level = 0;
    }
}
