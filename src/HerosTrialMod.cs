using Microsoft.Xna.Framework;
using Triforge.Api;

namespace HerosTrial;

/// <summary>
/// Challenges to be ticked one by one as a new game begins, then sealed: fewer hearts, no healing, one life, a blunt sword,
/// clocks, curses... and the figures of the whole game at its end, won or lost. A trial begins once Zelda is safe, with the
/// uncle's sword in a second chest at home; from there it changes rules, never a place: the items, the enemies and the doors
/// are where the game has them, and the game can always be finished.
/// It was "No boss hearts" at first: that challenge is one of these.
/// </summary>
public sealed class HerosTrialMod : Mod
{
    public override string Id => "HerosTrial";
    public override string Name => "Hero's Trial";
    public override Version Version => new(2, 2, 0);
    public override string Author => "Triforge";
    public override string Website => "https://github.com/Lejiww/Triforge-HerosTrial";
    public override string Description =>
        "Challenges for the original game, chosen as a new game begins and sealed until its end: one life, no healing, a blunt sword, clocks, curses... " +
        "Or a quest: a few goals drawn at random, a bingo card, goals without end. They all add up, alone or with several players. " +
        "At the end, won or lost, the figures of your whole adventure. Everything explained: https://github.com/Lejiww/Triforge-HerosTrial/wiki";

    private Trial _trial;
    private HeartRules _hearts;
    private SupplyRules _supplies;
    private bool _black;

    // The server decides: everybody in a game plays the same challenges, the host's.
    public override void LoadServer(ModServer server)
    {
        server.Share("trial", () => _trial?.Playing?.Challenges ?? new Challenges());
        server.Share("start", () => _trial?.Run?.ZeldaSafe == true);
    }

    public override void Load(ModContext ctx)
    {
        Test.Listen();
        _trial = new Trial(ctx);
        var start = new StartRules(_trial);
        _trial.Begun += start.Begun;
        Curses curses = null;
        _hearts = new HeartRules(_trial, ctx.LoadImage("Content/empty-heart.png"));
        var fights = new FightRules(_trial, c => curses?.On(c) == true);
        _supplies = new SupplyRules(_trial);
        var clock = new ClockRules(_trial, fights);
        curses = new Curses(_trial);
        var quest = new QuestRules(_trial);
        var team = new Team(_trial);
        Game.Items.Inventory.AddPage(new QuestPage(_trial));
        _ = new TrialHud(_trial, clock, ctx.Settings);
        _ = new BingoCard(_trial, ctx);
        foreach (var (id, name, about) in s_achievements)
            ctx.Achievements.Add(id, name, about);

        ctx.AddMenu("Hero's Trial", () => TrialPage.Build(_trial, ctx.Settings));
        ctx.Server.OnShared<Challenges>("trial", hosts => _trial.Host(ctx.Server.IsRemote ? hosts : null));
        ctx.Server.OnShared<bool>("start", safe => { start.Hosts = safe; start.Apply(); });
        _trial.Changed += () =>
        {
            start.Apply();
            fights.Apply();
            _supplies.Apply();
            _supplies.TakenUp();
            curses.Apply();
            _hearts.TakenUp();
            team.TakenUp();
        };
        Game.Events.Frame.Ended.Subscribe(_ =>
        {
            _hearts.Frame();
            team.Frame();
            fights.Frame();
            _supplies.Frame();
            clock.Frame();
            curses.Frame();
            quest.Frame();
            start.Frame();
            _trial.Frame();
            Test.Log(ctx, _trial);
            if (_trial.IsChoosing) _black = true;
            else if (Game.World.Module is GameModule.Dungeon or GameModule.Overworld or GameModule.SpawnSelect or < GameModule.LoadingFile) _black = false;
        });
        // The choice made, the picture stays black until the game plays: the file select's last frames are not seen again.
        Game.Ui.Hud.AddFixed(p => { if (_black || _trial.IsChoosing) p.Fill(new Rectangle(0, 0, p.Width, p.Height), Color.Black); });
    }

    public override void PostLoad(ModContext ctx)
    {
        _hearts.Show();
        _trial.NameFiles();
    }

    public override void OnSaving(ModFileData data) => _trial.Put(data);

    private static readonly (string Id, string Name, string About)[] s_achievements =
    {
        ("won", "Trial won", "Finish the game with at least one challenge."),
        ("hardcore", "Hardcore", "Win the Hardcore trial: one life, no healing, twice the damage."),
        ("onehit", "Untouched", "Win the One hit trial."),
        ("blunt", "By other means", "Win the Blunt sword trial."),
        ("clock", "In good time", "Win the Against the clock trial."),
        ("cursed", "The end of the road", "Win The cursed road."),
        ("quest", "As fast as the wind", "Reach every goal of a quest."),
        ("bingo", "Bingo!", "Win a card."),
        ("card", "Nothing left to do", "Fill a whole card."),
        ("endless", "The long road", "Reach 15 goals in a quest without end."),
        ("level20", "Hero among heroes", "Win a trial of level 20 or more."),
    };
}
