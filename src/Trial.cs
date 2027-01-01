using Triforge.Api;
using Triforge.Presentation.Hd;

namespace HerosTrial;

/// <summary>
/// Keeps the trial of the game file played: begun with a new game, taken up again with its file, lost when the last life is,
/// won when Ganon falls or a quest's last goal is reached. Over, its game is too: the figures, then the title, and its game file
/// shows them again each time it is started.
/// </summary>
internal sealed class Trial
{
    private const string Key = "Run", Locks = "Locked", Past = "History", Waiting = "NotChosen";
    private const int Kept = 30;

    private readonly ModContext _ctx;
    private Challenges _hosts;   // those of the game joined, while playing in another player's
    private Run _run;
    private Run _own;            // the furthest this player's own has been, while another moment or another game is played
    private bool _dirty, _told, _choosing;
    private Func<int, string> _others;   // what another mod (a randomizer) says of a file that is its own
    private int _sinceSaved, _end, _askIn;   // (frames)

    /// <summary>A trial is taken up, begun or over: the rules are set or put back.</summary>
    public event Action Changed;
    /// <summary>A trial has just begun, with Zelda safe already.</summary>
    public event Action Begun;
    /// <summary>He fell for good, in the game over's scene (or with the game left meanwhile).</summary>
    public event Action Fell;

    public Trial(ModContext ctx)
    {
        _ctx = ctx;
        Game.Events.Game.FileStarted.Subscribe(_ => FileStarted(), HandlerOrder.Last);
        Game.Events.Game.StateLoaded.Subscribe(_ => WentBack(r => r.StatesLoaded++), HandlerOrder.Last);
        Game.Replay.Rewound.Subscribe(() => WentBack(r => r.Rewinds++), HandlerOrder.Last);
        Game.Events.Game.Reset.Subscribe(_ => Leave());
        Game.Events.Player.Died.Subscribe(_ => { if (Playing is { } r) { r.Falling = true; Save(); } });
        Game.Events.Story.Ended.Subscribe(_ => { if (Playing is { Quest: null }) Win(); });
        Game.Events.FileSelect.FileErased.Subscribe(e => { Lock(e.File, null); Wait(e.File, false); });
        Game.Events.FileSelect.FileCreated.Subscribe(e => { Lock(e.File, null); Wait(e.File, false); });
        Game.Events.FileSelect.FileCopied.Subscribe(e => { Lock(e.To, LockedAs(e.From)); Wait(e.To, Waits(e.From)); });
    }

    /// <summary>Once every mod is loaded: the line under a file's name on the file select, or another mod's (a randomizer's) for a file with no trial.</summary>
    public void NameFiles()
    {
        _others = Game.Story.FileChapter;
        Game.Story.FileChapter = file => Chapter(file) ?? _others?.Invoke(file);
    }

    // ---- what counts now --------------------------------------------------------------------------------------------
    /// <summary>The trial of the game file played, going on or over; null: none.</summary>
    public Run Run => _run;
    /// <summary>The trial going on; null: none, or it is over.</summary>
    public Run Playing => _run is { State: RunState.Playing } && !Joined ? _run : null;
    /// <summary>The challenges that count now: this game's, or the host's in theirs.</summary>
    public Challenges Rules => Joined ? _hosts ?? s_none : Playing?.Challenges ?? s_none;
    public bool Joined => _ctx.Server.IsRemote;
    /// <summary>The game played is this player's own.</summary>
    public bool IsOwn => !Joined && !Foreign;
    private static readonly Challenges s_none = new();

    /// <summary>The host's challenges came (null: this game is its own again).</summary>
    public void Host(Challenges hosts)
    {
        _hosts = hosts;
        Changed?.Invoke();
    }

    // A game that is not this player's: a replay watched, another player's played from this device. The trial goes on in it as it did or
    // does there, all of it, or the two games would not be the same any more; nothing of it is kept here.
    private bool Foreign => !_ctx.FileData.IsOwn;
    private bool IsGuest => Foreign && !Game.Replay.IsPlaying;

    // ---- a game file starts -----------------------------------------------------------------------------------------
    private void FileStarted()
    {
        (_run, _own, _told, _end, _choosing, _askIn) = (null, null, false, 0, false, 0);
        if (Joined || Foreign)
            _run = Joined ? null : Written();
        else if (LockedAs(_ctx.FileData.File) is { } lost)
        {
            ShowOver(lost);
            return;
        }
        else if (Test.Asked != null || _ctx.FileData.IsNewFile || Waits(_ctx.FileData.File))
        {
            (_choosing, _askIn) = (true, 2);
            return;
        }
        else
        {
            _run = Written();
            if (_run != null && IsOver(_run))
            {
                ShowOver(_run.Id);   // (a copy of its game file too, or its lock is gone)
                return;
            }
            if (Playing is { } again)
                Compare(again);
            if (BeganLater)
                StartRules.TellStory();   // (the program was closed before the game was ever saved)
        }
        if (Playing is { Falling: true })
            Fall();   // the program was closed as he fell
        Changed?.Invoke();
    }

    private Run Written() => _ctx.FileData.Get<SealedRun>(Key)?.Open();

    private bool IsOver(Run run) => run.State != RunState.Playing || History.Exists(r => r.Id == run.Id && r.State != RunState.Playing);

    // What the trial is played with today, against what it was begun with: written once for all, shown with its figures.
    private void Compare(Run run)
    {
        foreach (var change in PlayedWith.Now().ChangedSince(run.With))
            if (!run.Changes.Contains(change))
                run.Changes.Add(change);
        run.PlayedWithout |= _ctx.FileData.WasPlayedWithout;
        run.Copied |= run.File != _ctx.FileData.File;
        if (run.Changes.Count > 0 || !run.Clean)
            _ctx.Log($"not as it began: {string.Join(", ", run.Changes)} {(run.PlayedWithout ? "played without the mod " : "")}{(run.Copied ? "a copy of its file " : "")}{(run.Altered ? "changed by hand" : "")}");
        Save();
    }

    private Run NewRun(Challenges chosen, int draw)
    {
        var run = new Run { Challenges = chosen, Hero = Hero(), File = _ctx.FileData.File, With = PlayedWith.Now() };
        run.Quest = Quest.Draw(chosen, draw, run);
        return run;
    }

    // At the game's next frame: no frame is played while a page is open, so those that other mods opened as the file started (a
    // randomizer's, where the seed is chosen) come before, and this one not at all when the player went back to the title from there.
    private void Ask()
    {
        if (Test.Asked is { } asked)
        {
            Begin(asked, asked.OfTheDay ? Codes.Today : Test.Draw);
            return;
        }
        Wait(_ctx.FileData.File, true);   // (left without an answer, or the program closed: asked again the next time)
        Game.Ui.Screens.Open(new ChoicePage(_ctx.Settings, StartRules.Fits(_others?.Invoke(_ctx.FileData.File)), Begin, () =>
        {
            _choosing = false;
            Game.Ui.Title.Show();
        }).Menu());
    }

    private void Begin(Challenges chosen, int draw)
    {
        _choosing = false;
        Wait(_ctx.FileData.File, false);
        bool safe = chosen.Any && StartRules.Fits(_others?.Invoke(_ctx.FileData.File));
        if (safe)
            StartRules.TellStory();   // (before the quest is drawn: what is done already is not asked for)
        _run = chosen.Any ? NewRun(chosen, draw) : null;
        if (_run != null)
            (_run.CurseIn, _run.Frames, _run.ZeldaSafe) = (chosen.Curses * 3600, Test.Clock, safe);
        if (_run != null)
            _ctx.Log($"file {_ctx.FileData.File}: {chosen.Mode}, level {chosen.Level}, code {_run.Code}: {string.Join(", ", chosen.On().Select(c => c.Name))}" + (_run.Quest is { } q ? $", {q.Day ?? "drawn"}: {string.Join(", ", q.Goals.Select(g => g.Id))}" : ""));
        Save();
        Changed?.Invoke();
        if (safe)
        {
            Game.Story.StartAgain();   // (the night's house is there already: the morning's, with its second chest)
            Begun?.Invoke();
        }
    }

    // It began after the rescue, and the game is at a moment from before that.
    private bool BeganLater => _run is { ZeldaSafe: true } && Game.Story.Progress < StoryProgress.ZeldaRescued;

    private string Hero() => Game.Ui.FileSelect.FileName(_ctx.FileData.File)?.Trim();

    private void Leave()
    {
        _run = _own = null;
        (_choosing, _askIn) = (false, 0);
        Changed?.Invoke();
    }

    /// <summary>The choice is on: the picture behind it stays black until the game begins.</summary>
    public bool IsChoosing => _choosing;

    // ---- back to another moment -------------------------------------------------------------------------------------
    // The game is at another moment, and the mod's data with it. The trial does not go back: of what is known of it, the furthest.
    private void WentBack(Action<Run> count)
    {
        var then = Written();
        if (Joined || Foreign)
        {
            _run = Joined ? null : then;
            Changed?.Invoke();
            return;
        }
        int file = _ctx.FileData.File;
        var written = _ctx.FileData.GetOf<SealedRun>(file, Key)?.Open();
        then ??= written;   // (a moment from before the mod was there: the file has a trial all the same)
        if (then != null)
        {
            foreach (var other in new[] { _own, written })
                if (other != null && other.Id == then.Id && other.Frames >= then.Frames)
                    then = other;
            count(then);
        }
        _run = then;
        if (_run != null && IsOver(_run))
        {
            ShowOver(_run.Id);
            return;
        }
        if (_run is { Falling: true })
            Fall();
        Save();
        Changed?.Invoke();
        if (BeganLater)
        {
            StartRules.TellStory();
            if (InPlay)
                Game.Story.StartAgain();   // (else the house is not there yet: it comes as the story says now)
        }
    }

    // ---- each frame -------------------------------------------------------------------------------------------------
    /// <summary>The trial goes on, and the game is in the file (its menus and scenes too).</summary>
    public bool Counts => Playing != null && InPlay;

    /// <summary>From the file's start to its end, but the scenes where he falls or leaves: there his hearts are the game's to set.</summary>
    public static bool InPlay => Game.World.Module is >= GameModule.PreDungeon and <= GameModule.GanonEmerges and not (GameModule.GameOver or GameModule.SaveAndQuit or GameModule.Attract);

    public void Frame()
    {
        if (_askIn > 0 && --_askIn == 0)
            Ask();
        TellTheEnd();
        if (Playing is not { } run)
            return;
        if (!Foreign)
            _own = run;
        bool choice = Game.Ui.GameOver.IsChoosing;
        if (choice && run.Falling)
            Fall();
        if (Playing == null)
            return;
        if (!InPlay)
            return;
        run.Falling = false;   // (a fairy came, or he goes on)
        run.Frames++;
        // A hit, a fall, the time: written soon after, whether the game is saved or not.
        if (++_sinceSaved >= (_dirty ? 60 : 900))
            Save();
    }

    /// <summary>Something happened that must not be lost.</summary>
    public void Touch() => _dirty = true;

    private void Fall()
    {
        var run = _run;
        run.Falling = false;
        run.Deaths++;
        run.Health = 0;   // (he comes back with the game's hearts)
        if (run.Challenges.Lives > 0 && run.LivesLeft <= 0)
        {
            Lose(run.Cause ?? "a wound");
            return;
        }
        Fell?.Invoke();
        Save();
    }

    // ---- the end ----------------------------------------------------------------------------------------------------
    /// <summary>The trial is lost, for good.</summary>
    public void Lose(string cause)
    {
        if (Playing is not { } run)
            return;
        (run.State, run.Cause, run.Place, run.Ended) = (RunState.Lost, cause, run.Place ?? Places.Here(), DateTime.Now);
        _ctx.Log($"lost to {cause}, {run.Place}, after {Run.Time(run.Frames)}");
        if (!Foreign)
        {
            if (run.Quest is { Kind: QuestKind.Endless, Reached: >= 15 })
                _ctx.Achievements["endless"]?.Unlock();
            Remember(run);
            Lock(_ctx.FileData.File, run.Id);
            Save();
        }
        Changed?.Invoke();
        if (IsGuest)
            Game.Ui.Screens.Open(new ResultPage(new[] { run }) { ForGuests = true });
        else
            ShowOver(run.Id);
    }

    /// <summary>The trial is won: Ganon fell, or the quest's last goal is reached.</summary>
    public void Win()
    {
        if (Playing is not { } run)
            return;
        (run.State, run.Cause, run.Place, run.Ended) = (RunState.Won, null, null, DateTime.Now);
        _ctx.Log($"won after {Run.Time(run.Frames)}, score {run.Score}");
        Changed?.Invoke();
        if (Foreign)
            return;
        Remember(run);
        Save();
        if (run.Quest is { } quest)
        {
            _ctx.Achievements[quest.Kind == QuestKind.Bingo ? "bingo" : "quest"]?.Unlock();
            if (quest.Kind == QuestKind.Bingo && quest.Goals.All(g => g.Reached))
                _ctx.Achievements["card"]?.Unlock();
            return;
        }
        _ctx.Achievements["won"]?.Unlock();
        _ctx.Achievements[run.Challenges.Mode switch { "Hardcore" => "hardcore", "One hit" => "onehit", "Blunt sword" => "blunt", "Against the clock" => "clock", "The cursed road" => "cursed", _ => "" }]?.Unlock();
        if (run.Challenges.Level >= 20)
            _ctx.Achievements["level20"]?.Unlock();
    }

    // A trial won, and nothing is played after it. A quest: as the last goal is reached, the end of a dungeon (the hearts filled up, the turn
    // with the sword), then the figures with its music going on. Ganon: the game's own ending, and the figures on its last picture.
    private const int TheEnd = 38, Shown = 240, Breath = 45;
    private void TellTheEnd()
    {
        if (_told || _run is not { State: RunState.Won } run)
            return;
        if (run.Quest == null)
        {
            if (Game.World.Module != GameModule.Credits || Game.Memory.submodule_index != TheEnd || ++_end < Shown)
                return;
            _told = true;
            ShowWon(run);
        }
        else if (!Game.Cutscenes.IsRunning && (Game.World.IsPlaying || IsCelebrating))   // (and again, had something cut it short)
            new Cutscene().Safe().Wait(IsCelebrating ? 0 : Breath).Victory().Do(() =>
            {
                _told = true;
                Game.Sound.PlayMusicAfter(MusicTrack.CrystalMaiden);   // (as at a dungeon's end: the page may be read for long)
                ShowWon(run);
            }).WaitUntil(() => false).Start();   // (nothing moves behind the page, for those who are still there: the title ends it)
    }

    /// <summary>The game plays the end of a dungeon.</summary>
    public static bool IsCelebrating => Game.World.Module is GameModule.BossVictoryPendant or GameModule.BossVictoryCrystal or GameModule.MirrorWarp;

    private void ShowWon(Run run) => Game.Ui.Screens.Open(new ResultPage(new[] { run }, 0, History) 
    {
        KeepsMusic = true,
        ForGuests = IsGuest,
        Left = IsGuest ? null : Game.Ui.Title.Show,
    });

    // A trial that is over, its game file started again (or it is lost just now): its figures, then the title.
    private void ShowOver(string id)
    {
        var run = History.Find(r => r.Id == id) ?? _run;
        _run = null;
        Changed?.Invoke();
        if (run == null)
            return;
        _choosing = true;   // (black behind)
        Game.Ui.Screens.Open(new ResultPage(new[] { run }) { Left = () => { _choosing = false; Game.Ui.Title.Show(); } });
    }

    // ---- what is kept -----------------------------------------------------------------------------------------------
    public List<Run> History => _ctx.Settings.Get(Past, new List<SealedRun>()).Select(r => r.Open()).Where(r => r != null).ToList();

    private void Remember(Run run)
    {
        var all = History;
        all.RemoveAll(r => r.Id == run.Id);
        all.Insert(0, run);
        // (a trial that locks a file stays, however old)
        var locks = LockOf().Values;
        for (int i = all.Count - 1; i >= Kept; i--)
            if (!locks.Contains(all[i].Id))
                all.RemoveAt(i);
        _ctx.Settings.Set(Past, all.Select(SealedRun.Of).ToList());
    }

    private Dictionary<int, string> LockOf() => _ctx.Settings.Get(Locks, new Dictionary<int, string>());
    private string LockedAs(int file) => LockOf().GetValueOrDefault(file);

    private void Lock(int file, string run)
    {
        var all = LockOf();
        if (all.GetValueOrDefault(file) == run)
            return;
        if (run == null) all.Remove(file);
        else all[file] = run;
        _ctx.Settings.Set(Locks, all);
    }

    // The game files whose challenges are still to be chosen.
    private bool Waits(int file) => _ctx.Settings.Get(Waiting, new List<int>()).Contains(file);
    private void Wait(int file, bool on)
    {
        if (Waits(file) == on)
            return;
        var all = _ctx.Settings.Get(Waiting, new List<int>());
        if (on) all.Add(file);
        else all.Remove(file);
        _ctx.Settings.Set(Waiting, all);
    }

    public void Save()
    {
        (_dirty, _sinceSaved) = (false, 0);
        if (Joined || Foreign || _ctx.FileData.File == 0)
            return;
        Put(_ctx.FileData);
        _ctx.FileData.Save();
    }

    /// <summary>The trial as it is now, into the game file's data.</summary>
    public void Put(ModFileData data)
    {
        if (Joined)
            return;
        if (_run != null) data.Set(Key, SealedRun.Of(_run));
        else data.Remove(Key);
    }

    // The line under a file's name on the file select.
    private string Chapter(int file)
    {
        if (LockedAs(file) != null)
            return "Trial lost";
        return _ctx.FileData.GetOf<SealedRun>(file, Key)?.Open() switch
        {
            { State: RunState.Won } => "Trial won",
            { State: RunState.Playing } run => run.Challenges.Mode,
            _ => null,
        };
    }
}

/// <summary>The words for where Link is.</summary>
internal static class Places
{
    public static string Here()
    {
        if (Game.World.CurrentDungeon is { } dungeon)
            return "in " + dungeon.Name;
        if (Game.World.IsIndoors)
            return "indoors, in the " + Game.World.Name;
        var names = MapPlaceNames.Now[Game.World.IsDarkWorld ? 1 : 0];
        var near = names.OrderBy(n => Far(n.Item1, n.Item2)).FirstOrDefault();
        return near.Item3 != null && Far(near.Item1, near.Item2) < 600 * 600 ? "near " + near.Item3 : "in the " + Game.World.Name;
    }

    private static long Far(int x, int y) => (long)(x - Game.Link.X) * (x - Game.Link.X) + (long)(y - Game.Link.Y) * (y - Game.Link.Y);
}
