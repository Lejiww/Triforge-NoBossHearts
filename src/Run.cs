using Triforge.Api;

namespace HerosTrial;

/// <summary>Where a trial stands.</summary>
public enum RunState { Playing, Lost, Won }

/// <summary>What is known of one dungeon in a trial.</summary>
public sealed class DungeonRecord
{
    public string Name { get; set; }
    /// <summary>The frames spent in it, and those on its clock: since he came in, or since he last fell there.</summary>
    public long Frames { get; set; }
    public long Clock { get; set; }
    public bool Done { get; set; }
}

/// <summary>
/// A trial being played, or over: what was chosen, and all that is counted for its end. It only goes forward: a save state
/// loaded or a game left unsaved gives back neither a life nor the time.
/// </summary>
public sealed class Run
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public Challenges Challenges { get; set; } = new();
    public RunState State { get; set; }
    public DateTime Started { get; set; } = DateTime.Now;
    public DateTime? Ended { get; set; }
    /// <summary>The hero's name, as written on the file select.</summary>
    public string Hero { get; set; }
    /// <summary>The game file it began in.</summary>
    public int File { get; set; }
    /// <summary>What it was begun with, never changed after; and what was not the same any more, one day or another.</summary>
    public PlayedWith With { get; set; }
    public List<string> Changes { get; set; } = new();
    /// <summary>Lost: to what, and where.</summary>
    public string Cause { get; set; }
    public string Place { get; set; }

    /// <summary>It began with Zelda safe already, and the sword in a chest at home (<see cref="StartRules"/>).</summary>
    public bool ZeldaSafe { get; set; }

    /// <summary>The frames played (60 a second), the game's own menus counted, the pause menu not.</summary>
    public long Frames { get; set; }
    /// <summary>Link's health when last seen, in eighths of a heart: a game taken up again gives none back where nothing heals.</summary>
    public int Health { get; set; }
    /// <summary>Several players: the same for the others who stand, and for those who left; how many lie there, about to get up.</summary>
    public List<int> Others { get; set; } = new();
    public List<int> Gone { get; set; } = new();
    public List<PlayerColor> Lying { get; set; } = new();
    /// <summary>No life was left for those: they watch, and no more than so many stand from then on (0: nobody is out).</summary>
    public List<PlayerColor> Out { get; set; } = new();
    public int Places { get; set; }
    /// <summary>He is falling: the program closed now, he fell all the same.</summary>
    public bool Falling { get; set; }
    public int Deaths { get; set; }

    public int Hits { get; set; }
    public int Lost { get; set; }   // eighths of a heart
    public int Pits { get; set; }
    public int Enemies { get; set; }
    public List<string> Bosses { get; set; } = new();
    public List<DungeonRecord> Dungeons { get; set; } = new();
    public int RupeesFound { get; set; }
    public int RupeesSpent { get; set; }
    public int Items { get; set; }
    public int Potions { get; set; }
    public int Fairies { get; set; }
    public int Chests { get; set; }
    public int Pieces { get; set; }
    public int Swum { get; set; }      // frames
    public int Dashed { get; set; }    // frames
    /// <summary>The enemies beaten and the frames walked since he was last hurt, and the most in a row.</summary>
    public int Streak { get; set; }
    public int BestStreak { get; set; }
    public int Unhurt { get; set; }
    public int EbbIn { get; set; }     // frames until the next half heart leaves him

    /// <summary>The quest drawn for it; null: the whole game is what it asks.</summary>
    public Quest Quest { get; set; }

    public Curse Curse { get; set; }
    public int CurseLeft { get; set; }   // frames
    public int CurseIn { get; set; }     // frames until the next one
    public int CursesBorne { get; set; }

    /// <summary>Save states loaded, and times gone back: the figures say so.</summary>
    public int StatesLoaded { get; set; }
    public int Rewinds { get; set; }
    /// <summary>Its figures were changed by hand; its game was played with the mod off; it goes on in a copy of its game file.</summary>
    public bool Altered { get; set; }
    public bool PlayedWithout { get; set; }
    public bool Copied { get; set; }

    /// <summary>What a friend enters to play the same trial, its quest the same; null: it was begun before there were codes.</summary>
    internal string Code => _code ??= Quest is { Number: < 0 } ? null : Codes.Of(Challenges, Quest?.Number ?? 0);
    private string _code;
    internal int LivesLeft => Challenges.Lives - Deaths;
    internal int DungeonsDone => Dungeons.Count(d => d.Done);
    internal bool Clean => StatesLoaded + Rewinds == 0 && !Altered && !PlayedWithout && !Copied;

    /// <summary>A hundred a dungeon and a thousand for Ganon, or what each goal of the quest is worth, more by a tenth for each point of the trial's level.</summary>
    internal int Score => (Quest is { } q ? q.Worth + q.Made.Count() * 100 : DungeonsDone * 100 + (State == RunState.Won ? 1000 : 0)) * (10 + Challenges.Level) / 10;

    /// <summary>The same kind of race: their times can be compared.</summary>
    internal bool Races(Run other) => Quest != null && Quest.Kind != QuestKind.Endless && other.Quest?.Kind == Quest.Kind && Challenges.Goals == other.Challenges.Goals && Challenges.Lines == other.Challenges.Lines
        && Challenges.QuestLength == other.Challenges.QuestLength && Challenges.Among == other.Challenges.Among;

    internal static string Time(long frames) => $"{frames / 216000}:{frames / 3600 % 60:00}:{frames / 60 % 60:00}";
    internal static string Short(long frames) => frames >= 216000 ? Time(frames) : $"{frames / 3600}:{frames / 60 % 60:00}";
}
