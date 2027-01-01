using System.Text.Json;
using Triforge.Api;

namespace HerosTrial;

/// <summary>
/// What a trial asks of the player: each challenge is on or off, and they add up. Chosen as the game begins, then kept with
/// its game file and never changed. Only rules: nothing of the game's is moved, and what the story needs is always left.
/// </summary>
public sealed class Challenges
{
    // Life
    public bool NoBossHearts { get; set; }
    /// <summary>The bosses that leave a heart all the same, by their dungeon (<see cref="Bosses"/>).</summary>
    public List<string> KeptHearts { get; set; } = new();
    public bool NoPieces { get; set; }
    public bool ThreeHearts { get; set; }
    public bool OneHit { get; set; }
    // Healing
    public bool NoPotions { get; set; }
    public bool NoFairies { get; set; }
    public bool NoHearts { get; set; }
    public bool NoHealing { get; set; }
    // Falls
    /// <summary>How many times Link may fall in the whole game before it is lost; 0: as often as he likes.</summary>
    public int Lives { get; set; }
    // Fights
    /// <summary>How many times harder he is hurt: 1, 2 or 4.</summary>
    public int Damage { get; set; } = 1;
    public bool ToughEnemies { get; set; }
    public bool BluntSword { get; set; }
    public bool NoShield { get; set; }
    public bool NoMail { get; set; }
    /// <summary>A boss that touches Link fells him.</summary>
    public bool PerfectBosses { get; set; }
    /// <summary>A pit that hurts kills.</summary>
    public bool DeadlyPits { get; set; }
    // Supplies
    public bool FewBombs { get; set; }
    public bool FewArrows { get; set; }
    public bool LittleMagic { get; set; }
    public bool EmptyShops { get; set; }
    /// <summary>The rupees each hit costs.</summary>
    public int Toll { get; set; }
    // Time, in minutes (0: none)
    public int GameLimit { get; set; }
    public int DungeonLimit { get; set; }
    /// <summary>Minutes between two curses (0: none).</summary>
    public int Curses { get; set; }
    /// <summary>A curse that never lifts.</summary>
    public Curse Forever { get; set; }
    /// <summary>Minutes between two half hearts that leave him by themselves (0: never).</summary>
    public int Ebb { get; set; }

    // A quest: goals to reach as fast as possible, in place of the whole game
    public QuestKind Quest { get; set; }
    public int Goals { get; set; } = 3;
    /// <summary>The lines to make on a card.</summary>
    public int Lines { get; set; } = 1;
    /// <summary>1 short, 2 medium, 3 long, 0 any.</summary>
    public int QuestLength { get; set; } = 1;
    public GoalKind Among { get; set; }
    public bool OfTheDay { get; set; }
    /// <summary>Minutes to do it in (0: as many as needed).</summary>
    public int QuestLimit { get; set; }

    /// <summary>What does not count is as it is at first, so that two trials alike are the same.</summary>
    internal Challenges Tidy()
    {
        var first = new Challenges();
        if (Quest != QuestKind.Goals) (Goals, Among) = (first.Goals, first.Among);
        if (Quest != QuestKind.Bingo) Lines = first.Lines;
        if (Quest is QuestKind.None or QuestKind.Endless) (QuestLength, QuestLimit) = (first.QuestLength, first.QuestLimit);
        if (Quest == QuestKind.None) OfTheDay = false;
        else (GameLimit, DungeonLimit) = (0, Quest == QuestKind.Endless ? 0 : DungeonLimit);   // (a quest has its own clock)
        return this;
    }
    /// <summary>The minutes the whole trial may take; 0: no limit.</summary>
    internal int Limit => Quest == QuestKind.None ? GameLimit : QuestLimit;

    // What a challenge holds of the others.
    internal bool PiecesGone => NoPieces || ThreeHearts;
    internal bool PotionsGone => NoPotions || NoHealing;
    internal bool FairiesGone => NoFairies || NoHealing;
    internal bool HeartsGone => NoHearts || NoHealing;
    internal bool LeavesHeart(string boss) => !ThreeHearts && (!NoBossHearts || KeptHearts.Contains(boss));

    internal Challenges Copy() => JsonSerializer.Deserialize<Challenges>(JsonSerializer.Serialize(this));
    internal bool Same(Challenges other) => JsonSerializer.Serialize(this) == JsonSerializer.Serialize(other);
    internal bool Any => On().Any();
    internal int Level => On().Sum(c => c.Points);

    /// <summary>Those that are on: the name, and what each counts in the trial's level.</summary>
    internal IEnumerable<(string Name, int Points)> On()
    {
        if (Quest == QuestKind.Goals) yield return ($"{(OfTheDay ? "Quest of the day" : "Quest")}: {(Goals == 1 ? "one goal" : $"{Goals} goals")}", 1);
        if (Quest == QuestKind.Bingo) yield return ($"{(OfTheDay ? "Bingo of the day" : "Bingo")}: {(Lines == 1 ? "one line" : Lines == HerosTrial.Quest.AllLines.Length ? "the whole card" : $"{Lines} lines")}", Lines switch { <= 2 => 1, <= 5 => 2, _ => 4 });
        if (Quest == QuestKind.Endless) yield return ("Quest without end", 2);
        if (QuestLimit > 0) yield return ($"The quest in {QuestLimit} minutes", QuestLimit switch { <= 30 => 4, <= 60 => 3, <= 90 => 2, _ => 1 });
        if (ThreeHearts) yield return ("Three hearts, never more", 4);
        else
        {
            int kept = KeptHearts.Count;
            if (NoBossHearts) yield return (kept == 0 ? "Bosses leave no heart" : $"Bosses leave no heart, but {kept}", kept < 5 ? 2 : 1);
            if (NoPieces) yield return ("No pieces of heart", 1);
        }
        if (OneHit) yield return ("One hit and Link falls", 10);
        if (NoHealing) yield return ("No healing at all", 6);
        else
        {
            if (NoPotions) yield return ("No potions", 1);
            if (NoFairies) yield return ("No fairies", 1);
            if (NoHearts) yield return ("No hearts to pick up", 2);
        }
        if (Lives > 0) yield return (Lives == 1 ? "One life" : $"{Lives} lives", Lives switch { 1 => 6, <= 3 => 4, <= 5 => 2, _ => 1 });
        if (Damage > 1 && !OneHit) yield return ($"Damage x{Damage}", Damage > 2 ? 5 : 3);
        if (ToughEnemies) yield return ("Enemies twice as tough", 2);
        if (BluntSword) yield return ("Blunt sword", 4);
        if (NoShield) yield return ("No shield", 1);
        if (PerfectBosses && !OneHit) yield return ("Flawless against bosses", 4);
        if (DeadlyPits && !OneHit) yield return ("Deadly pits", 2);
        if (NoMail && !OneHit) yield return ("No blue or red mail", 2);
        if (FewBombs) yield return ("Few bombs", 1);
        if (FewArrows) yield return ("Few arrows", 1);
        if (LittleMagic) yield return ("Little magic", 1);
        if (EmptyShops) yield return ("Empty shops", 1);
        if (Toll > 0) yield return ($"Each hit costs {Toll} rupees", Toll > 20 ? 2 : 1);
        if (GameLimit > 0) yield return ($"The whole game in {GameLimit / 60} hours", GameLimit switch { <= 120 => 6, <= 180 => 4, <= 240 => 3, <= 300 => 2, _ => 1 });
        if (DungeonLimit > 0) yield return ($"Each dungeon in {DungeonLimit} minutes", DungeonLimit switch { <= 10 => 4, <= 15 => 3, <= 20 => 2, _ => 1 });
        if (Curses > 0) yield return ($"A curse every {Curses} minutes", Curses switch { <= 3 => 4, <= 5 => 3, _ => 2 });
        if (Forever != Curse.None) yield return ($"For ever: {HerosTrial.Curses.NameOf(Forever).ToLowerInvariant()}", 3);
        if (Ebb > 0) yield return ($"Half a heart less every {(Ebb == 1 ? "minute" : $"{Ebb} minutes")}", Ebb switch { 1 => 4, <= 3 => 3, _ => 2 });
    }

    /// <summary>The trials ready made, as the choice's first line shows them, and what each is like to play.</summary>
    internal static readonly (string Name, string About, Challenges Set)[] Modes =
    {
        ("No trial", "The game exactly as it has always been, from the stormy night when Zelda calls for help. Nothing is added, and nothing is counted.", new()),
        ("No boss hearts", "Bosses keep their heart for themselves, so you end the game with ten hearts fewer than usual. The pieces of heart are still out there, and suddenly worth the detour.", new() { NoBossHearts = true }),
        ("Hardcore", "One life, no healing, and everything hurts twice as much. Fall once and the adventure is over for good. For players who know the game inside out.", new() { Lives = 1, NoHealing = true, Damage = 2 }),
        ("One hit", "The slightest touch brings Link down: an enemy, an arrow, a trap, a fall. You can try again as often as you like, so take your time and learn each room.", new() { OneHit = true }),
        ("Blunt sword", "Your sword cuts grass, but it no longer hurts anyone. You have to fight with everything else you find, and some items you never used become your best friends.", new() { BluntSword = true }),
        ("Against the clock", "Four hours to beat Ganon, and no more than twenty minutes in each dungeon. No time to get lost!", new() { GameLimit = 240, DungeonLimit = 20 }),
        ("The cursed road", "Every five minutes a curse falls on Link for 45 seconds. Slow steps, darkness, left and right the wrong way round... you never know which one comes next, or what you will be fighting when it does.", new() { Curses = 5, Lives = 5 }),
        ("Bare hands", "No shield, no better tunic, and never more than three hearts. Nothing protects you but your own footwork.", new() { NoShield = true, NoMail = true, ThreeHearts = true }),
        ("Empty pockets", "Shops have nothing to sell, bombs, arrows and magic are rare, and every hit costs you rupees. You will count everything before you use it.", new() { EmptyShops = true, FewBombs = true, FewArrows = true, LittleMagic = true, Toll = 20 }),
        ("Flawless", "Bosses have to be beaten without being hit once: a single touch and Link falls. They leave no heart either, so you do it for the glory.", new() { PerfectBosses = true, NoBossHearts = true }),
        ("Endless night", "The sun never rises: you only see what is close to Link, and the enemies waiting in the dark take twice as many blows. Go slowly.", new() { Forever = Curse.Night, ToughEnemies = true }),
        ("Upside down", "Left is right and up is down, for the whole game. It is funny for five minutes. Then you meet the first boss.", new() { Forever = Curse.Mirrored }),
        ("The pursuit", "Enemies are much faster than you remember, and a fall into a pit is the end of Link. Keep moving, but look where you put your feet.", new() { Forever = Curse.SwiftFoes, DeadlyPits = true }),
        ("Ebbing life", "Link loses half a heart every three minutes, whatever you do. It never takes the last one, but it makes you think twice before you wander off.", new() { Ebb = 3, Lives = 10 }),
        ("Random quest", "Forget Ganon for once. Three goals are drawn at random, all within reach in the first hours: find the boots, open ten chests, win a pendant... Do them in any order, as fast as you can.", new() { Quest = QuestKind.Goals }),
        ("Quest of the day", "Three goals, the same for everybody who plays today. Do it with your friends and compare your times. Tomorrow there will be three others.", new() { Quest = QuestKind.Goals, OfTheDay = true }),
        ("The long quest", "Five goals that take you deep into the Dark World, all the way to the last dungeons. Take your time, you will not do it in one sitting.", new() { Quest = QuestKind.Goals, Goals = 5, QuestLength = 3 }),
        ("One thing, fast", "One item to find, drawn at random, and the clock is running. Perfect when you only have an hour to play.", new() { Quest = QuestKind.Goals, Goals = 1, Among = GoalKind.Items, QuestLength = 1 }),
        ("Treasure hunt", "Five goals about treasure: chests, rupees, bottles, pieces of heart... It is all about remembering where things are hidden.", new() { Quest = QuestKind.Goals, Among = GoalKind.Treasures, Goals = 5, QuestLength = 1 }),
        ("Foe hunt", "Three goals about fighting: so many enemies to beat, several in a row without being hit, or the boss of a dungeon. It may take you as far as the Dark World.", new() { Quest = QuestKind.Goals, Among = GoalKind.Fights, QuestLength = 2 }),
        ("Bingo", "A card of 25 goals. Complete a line of five, across, down or from corner to corner, and you win. Look at the whole card before you start: choosing the right line is half the game.", new() { Quest = QuestKind.Bingo }),
        ("Bingo of the day", "A bingo card that is the same for everybody who plays today. Who will find the fastest line?", new() { Quest = QuestKind.Bingo, OfTheDay = true }),
        ("The whole card", "A bingo card on which one line is not enough: you have to reach all 25 goals. For those who never leave anything behind.", new() { Quest = QuestKind.Bingo, Lines = HerosTrial.Quest.AllLines.Length }),
        ("Quest without end", "You get one goal at a time while a clock runs down. Each goal you reach gives you more time, and brings the next one, a little farther away. How many can you do before it catches you?", new() { Quest = QuestKind.Endless }),
    };
    internal const string Mix = "My own mix";

    /// <summary>The ready made trial it is, or the player's own mix.</summary>
    internal string Mode => Modes.FirstOrDefault(m => m.Set.Same(this)).Name ?? Mix;
}

/// <summary>The bosses that leave a heart container, by their dungeon (another boss may be there: a randomizer's), in the story's order.</summary>
internal static class Bosses
{
    public static readonly (DungeonId Dungeon, string Boss, string Place)[] All =
    {
        (DungeonId.EasternPalace, "Armos Knights", "Eastern Palace"),
        (DungeonId.DesertPalace, "Lanmolas", "Desert Palace"),
        (DungeonId.TowerOfHera, "Moldorm", "Tower of Hera"),
        (DungeonId.PalaceOfDarkness, "Helmasaur King", "Palace of Darkness"),
        (DungeonId.SwampPalace, "Arrghus", "Swamp Palace"),
        (DungeonId.SkullWoods, "Mothula", "Skull Woods"),
        (DungeonId.ThievesTown, "Blind", "Thieves' Town"),
        (DungeonId.IcePalace, "Kholdstare", "Ice Palace"),
        (DungeonId.MiseryMire, "Vitreous", "Misery Mire"),
        (DungeonId.TurtleRock, "Trinexx", "Turtle Rock"),
    };
    /// <summary>The bosses that other mods add.</summary>
    public const string Others = "Others";

    public static string KeyOf(DungeonId? dungeon) => dungeon is { } d && All.Any(b => b.Dungeon == d) ? d.ToString() : Others;
    public static IEnumerable<string> Keys => All.Select(b => b.Dungeon.ToString()).Append(Others);

    /// <summary>The dungeons that end with a boss: those the clock counts.</summary>
    public static bool Ends(DungeonId d) => d is DungeonId.AgahnimsTower or DungeonId.GanonsTower || All.Any(b => b.Dungeon == d);
    public static int Dungeons => All.Length + 2;
}
