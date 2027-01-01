using Triforge.Api;

namespace HerosTrial;

/// <summary>The quests: a few goals in any order, a card of twenty-five, or one goal after the other against the clock.</summary>
public enum QuestKind { None, Goals, Bingo, Endless }

/// <summary>One goal of a quest, and when it was reached.</summary>
public sealed class GoalRecord
{
    public string Id { get; set; }
    /// <summary>What was counted already when it was asked for; -1: it is not its turn yet.</summary>
    public int From { get; set; } = -1;
    public int Now { get; set; }
    /// <summary>The trial's frame it was reached at; -1: not yet.</summary>
    public long At { get; set; } = -1;
    /// <summary>It was done already when its turn came (the quest without end).</summary>
    public bool Passed { get; set; }

    internal bool Reached => At >= 0;
    internal Goal Goal => Goals.Find(Id);
    /// <summary>"12/30", or nothing for what is had or not.</summary>
    internal string Progress => Goal is { Target: > 1 } g ? $"{Math.Min(Now, g.Target)}/{g.Target}" : "";
}

/// <summary>A quest being played: its goals, drawn whole as the game begins so that nothing is left to chance after.</summary>
public sealed class Quest
{
    public const int Side = 5;

    public QuestKind Kind { get; set; }
    /// <summary>The day it is the quest of ("2027-01-01"); null: drawn at random.</summary>
    public string Day { get; set; }
    /// <summary>The number it was drawn with, which its code gives to friends; -1: drawn before there were codes.</summary>
    public int Number { get; set; } = -1;
    public int Lines { get; set; }
    public List<GoalRecord> Goals { get; set; } = new();
    /// <summary>The quest without end: the frames left.</summary>
    public long Left { get; set; }
    /// <summary>The card, or the list, was shown as it began.</summary>
    public bool Shown { get; set; }

    internal int Reached => Goals.Count(g => g.Reached);
    /// <summary>The quest without end asks for one at a time.</summary>
    internal GoalRecord Current => Kind == QuestKind.Endless ? Goals.Find(g => !g.Reached && !g.Passed) : null;
    /// <summary>Those to be reached now.</summary>
    internal IEnumerable<GoalRecord> Open => Kind == QuestKind.Endless ? Current is { } one ? new[] { one } : Array.Empty<GoalRecord>() : Goals.Where(g => !g.Reached);
    internal int Worth => Goals.Where(g => g.Reached).Sum(g => (g.Goal?.Minutes ?? 0) * 2);

    /// <summary>The lines of a card: each as the places of its five goals.</summary>
    internal static readonly int[][] AllLines = Enumerable.Range(0, Side).Select(r => Enumerable.Range(0, Side).Select(c => r * Side + c).ToArray())
        .Concat(Enumerable.Range(0, Side).Select(c => Enumerable.Range(0, Side).Select(r => r * Side + c).ToArray()))
        .Append(Enumerable.Range(0, Side).Select(i => i * (Side + 1)).ToArray())
        .Append(Enumerable.Range(1, Side).Select(i => i * (Side - 1)).ToArray()).ToArray();
    internal IEnumerable<int[]> Made => Goals.Count < Side * Side ? Array.Empty<int[]>() : AllLines.Where(l => l.All(i => Goals[i].Reached));
    internal bool IsDone => Kind switch
    {
        QuestKind.Goals => Goals.All(g => g.Reached),
        QuestKind.Bingo => Made.Count() >= Lines,
        QuestKind.Endless => Current == null,
        _ => false,
    };

    // ---- the draw ---------------------------------------------------------------------------------------------------
    /// <summary>The quest of these challenges, drawn with a number: the same for everybody who has the same of both. The one of the day is drawn with the day's.</summary>
    internal static Quest Draw(Challenges c, int number, Run run)
    {
        if (c.Quest == QuestKind.None)
            return null;
        string day = c.OfTheDay ? Codes.DayOf(number) : null;
        var lot = new Lot(Lot.Of($"{day ?? number.ToString(System.Globalization.CultureInfo.InvariantCulture)} {c.Quest} {c.Goals} {c.Lines} {c.QuestLength} {c.Among}"));
        var quest = new Quest { Kind = c.Quest, Day = day, Number = number, Lines = c.Lines };
        var all = lot.Shuffle(HerosTrial.Goals.All).Where(g => g.Gone?.Invoke(c) != true).ToList();
        // (what is done already as the game begins - another mod gave it - is only left out at the end: the others stay the same for all)
        bool ToDo(Goal g) => g.Now(run) < g.Target;
        var drawn = Test.Goals is { } asked ? asked.Select(HerosTrial.Goals.Find).ToList() : c.Quest switch
        {
            QuestKind.Goals => Some(all.Where(ToDo).ToList(), c),
            QuestKind.Bingo => Card(all, c, lot, ToDo),
            _ => Road(all, lot).Where(ToDo).ToList(),
        };
        quest.Goals = drawn.Select(g => new GoalRecord { Id = g.Id }).ToList();
        if (c.Quest == QuestKind.Endless)
            quest.Left = 5 * 3600 - Test.Clock;   // (and what its first goal gives)
        else
            foreach (var g in quest.Goals)
                g.From = g.Goal.SinceAsked ? g.Goal.Now(run) : 0;
        return quest;
    }

    // Goals of the length asked for, never two of the same family; shorter ones when there are too few.
    private static List<Goal> Some(List<Goal> all, Challenges c)
    {
        var some = new List<Goal>();
        bool Fits(Goal g) => c.Among == GoalKind.All || g.Kind == c.Among;
        foreach (var from in new Func<Goal, bool>[] { g => Fits(g) && (c.QuestLength == 0 || g.Length == c.QuestLength), g => Fits(g) && g.Length < c.QuestLength, Fits, _ => true })
            foreach (var g in all)
                if (some.Count < c.Goals && from(g) && !some.Contains(g) && !some.Exists(o => o.Family == g.Family))
                    some.Add(g);
        return some.OrderBy(g => g.Minutes).ToList();
    }

    private static List<Goal> Card(List<Goal> all, Challenges c, Lot lot, Func<Goal, bool> toDo)
    {
        int longest = c.QuestLength == 0 ? 3 : c.QuestLength;
        var nearest = all.OrderBy(g => g.Length <= longest ? 0 : g.Minutes).ToList();
        var card = lot.Shuffle(nearest.Take(Side * Side));
        var others = new Queue<Goal>(nearest.Skip(Side * Side).Where(toDo));
        return card.Select(g => toDo(g) || others.Count == 0 ? g : others.Dequeue()).ToList();
    }

    // From the nearest to the farthest, with some chance in it.
    private static List<Goal> Road(List<Goal> all, Lot lot)
    {
        var left = all.OrderBy(g => g.Minutes).ToList();
        var road = new List<Goal>();
        while (left.Count > 0)
        {
            int i = lot.Next(Math.Min(6, left.Count));
            road.Add(left[i]);
            left.RemoveAt(i);
        }
        return road;
    }
}

/// <summary>A draw that is the same everywhere for the same seed (splitmix64).</summary>
internal sealed class Lot
{
    private ulong _state;
    public Lot(ulong seed) => _state = seed;
    public static ulong Of(string text) => BitConverter.ToUInt64(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text)));

    public int Next(int below)
    {
        ulong z = _state += 0x9E3779B97F4A7C15;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EB;
        return (int)((z ^ (z >> 31)) % (ulong)below);
    }

    public List<T> Shuffle<T>(IEnumerable<T> of)
    {
        var all = of.ToList();
        for (int i = all.Count - 1; i > 0; i--)
        {
            int j = Next(i + 1);
            (all[i], all[j]) = (all[j], all[i]);
        }
        return all;
    }
}

/// <summary>A quest in play: what is counted for it, its goals reached one by one, its end.</summary>
internal sealed class QuestRules
{
    private readonly Trial _trial;

    public QuestRules(Trial trial)
    {
        _trial = trial;
        Game.Events.World.ChestOpened.Subscribe(e => { if (_trial.Counts && e.Index >= 0) _trial.Playing.Chests++; });   // (not the chest game's)
        Game.Events.Player.ItemReceived.Subscribe(e => { if (_trial.Counts && e.Item == ReceiptId.PieceOfHeart) _trial.Playing.Pieces++; });
    }

    public void Frame()
    {
        if (!_trial.Counts || !Game.World.IsPlaying)
        {
            if (_trial.Counts && Trial.IsCelebrating && _trial.Playing.Quest is { Kind: not QuestKind.Endless } ending)
                Look(_trial.Playing, ending);   // (a boss's prize just taken: its dungeon's end is the quest's too)
            return;
        }
        var run = _trial.Playing;
        var link = Game.Link;
        run.Unhurt++;
        if (link.State == LinkState.Swimming) run.Swum++;
        if (link.IsDashing) run.Dashed++;
        if (run.Quest is not { } quest)
            return;
        if (!quest.Shown)
        {
            quest.Shown = true;
            if (_trial.IsOwn && Test.Win == 0)
                Game.Ui.Screens.Open(new QuestScreen(run));
        }
        if (quest.Kind == QuestKind.Endless && !Walk(run, quest))
            return;
        Look(run, quest);
    }

    // What is reached now.
    private void Look(Run run, Quest quest)
    {
        if (run.Frames % 6 != 0)
            return;
        if (Test.Win > 0 && run.Frames >= Test.Win)
            foreach (var at in quest.Goals)
                (at.At, at.Now) = (run.Frames, at.Goal.Target);
        foreach (var at in quest.Open.ToArray())
            if (at.Goal is { } goal && (at.Now = goal.Now(run) - at.From) >= goal.Target)
                Reach(run, quest, at);
        if (quest.IsDone)
            _trial.Win();
    }

    // The quest without end: the clock, and the next goal when its turn comes.
    private bool Walk(Run run, Quest quest)
    {
        while (quest.Current is { From: < 0 } next)
        {
            if (next.Goal is not { } goal || goal.Now(run) >= goal.Target && !goal.SinceAsked)
            {
                next.Passed = true;
                continue;
            }
            next.From = goal.SinceAsked ? goal.Now(run) : 0;
            // (its place on the way, less how far he is already; never under six minutes)
            int far = quest.Goals.Where(g => g.Reached || g.Passed).Select(g => g.Goal?.Minutes ?? 0).Append(run.ZeldaSafe ? Goal.Rescue : 0).Max();
            quest.Left += Math.Max(6, (goal.Minutes - far) * 13 / 10 + 4) * 3600L;
            Notice.Say(goal.Name, $"Goal {quest.Reached + 1}. Time left: {Run.Short(quest.Left)}", "next." + goal.Id);
            _trial.Touch();
        }
        if (--quest.Left > 0)
            return true;
        run.Place = Places.Here();
        _trial.Lose("the clock");
        return false;
    }

    private void Reach(Run run, Quest quest, GoalRecord at)
    {
        int lines = quest.Made.Count();
        (at.At, at.Now) = (run.Frames, at.Goal.Target);
        _trial.Touch();
        int made = quest.Made.Count() - lines;
        string where = quest.Kind switch
        {
            QuestKind.Goals => $"{quest.Reached} of {quest.Goals.Count}",
            QuestKind.Bingo => made > 0 ? $"A line! {lines + made} of {quest.Lines}" : $"{quest.Reached} on the card",
            _ => $"{quest.Reached} reached",
        };
        Game.Sound.PlayEffect(made > 0 || quest.Kind != QuestKind.Bingo ? SoundEffect.Secret : SoundEffect.RupeePickup);
        Notice.Say($"Goal reached: {at.Goal.Brief}", $"{where}, after {Run.Time(run.Frames)}", "goal." + at.Id);
    }
}
