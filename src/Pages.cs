using Triforge.Api;

namespace HerosTrial;

/// <summary>The choice of the challenges, as a new game begins: a trial ready made, or line by line. Leaving it goes back to the title.</summary>
internal sealed class ChoicePage
{
    private const string Last = "Chosen";

    private readonly ModSettings _settings;
    private readonly Action<Challenges, int> _begin;
    private readonly Action _left;
    private Challenges _now;
    private bool _begun;
    private readonly bool _zeldaSafe;   // a trial begins after the rescue in this game file
    private int _level = 10;
    private int _chance = Codes.Chance();   // what the quest will be drawn with
    private int? _day;                      // a quest of the day: the day of a friend's code, not today
    private string _entered;                // that code

    private int DrawnWith => _now.Quest == QuestKind.None ? 0 : _now.OfTheDay ? _day ?? Codes.Today : _chance;
    private string Code => Codes.Of(_now, DrawnWith);

    public ChoicePage(ModSettings settings, bool zeldaSafe, Action<Challenges, int> begin, Action left)
    {
        (_settings, _zeldaSafe, _begin, _left) = (settings, zeldaSafe, begin, left);
        _now = settings.Get<Challenges>(Last)?.Copy() ?? new Challenges();
    }

    public ModMenu Menu()
    {
        ModMenu menu = null;
        menu = new ModMenu("Hero's Trial", "Choose your challenges: they are sealed once the game begins")
            .Choice("Trial", Challenges.Modes.Select(m => (m.Name, m.Name, m.Set.Any ? $"{m.About}\n\n{Said(m.Set)}" : m.About))
                    .Append((Challenges.Mix, Challenges.Mix, "You have changed at least one line yourself, so this trial is all yours. To start again from one that is ready to play, take another name in this list.")).ToArray(),
                () => _now.Mode, Take, "A trial is a set of extra rules that lasts for the whole game. Take one that is ready to play, or change any line further down: whatever you turn on adds up.")
            .Button("Begin the game", () => { _begun = true; menu.Close(); },
                "The adventure starts with what you have chosen. Have a last look first: once it has begun nothing can be changed, neither to make it easier nor to make it harder.\n\n"
                + (_zeldaSafe ? "With a trial you play at once: Zelda is already safe, and your uncle's sword is in the second chest of your house. Without one, the story begins on its stormy night, as always.\n\n" : "")
                + "When it is over, won or lost, you will see everything that was counted on the way: your time, your falls, the enemies and bosses you beat, and your score.")
            .Header("The same trial for your friends")
            .Screen("Enter a code", () => Game.Ui.Screens.Open(new CodeScreen(FromCode)),
                "A friend gave you the code of their trial? Write it or paste it here: every line of these pages is set as theirs, and if there is a quest or a bingo card, your goals are the very same ones.\n\nYou both need the same version of Hero's Trial. With the Randomizer, share its seed too.")
            .Text(Told)
            .Button("Copy the code", () => Game.Ui.ClipboardText = Code,
                "The code goes to the clipboard, ready to be pasted in a message. It holds every challenge you have chosen and, for a quest or a bingo card, the draw itself. It works any day, for as many friends as you like.\n\nYou find it again once the game has begun: with your goals, in the mod's options, and with your figures at the end.", () => _now.Any)
            .Header("At random")
            .Choice("How hard", new[]
                {
                    (5, "5: gentle", "A few light rules, to bring some surprise to a game you know well."),
                    (10, "10: hard", "You will feel it from beginning to end, without it ever being unfair."),
                    (15, "15: harder", "Several serious rules at the same time. Expect to fall, more than once."),
                    (20, "20: merciless", "As cruel as it gets. Some draws will look impossible, and a few of them nearly are."),
                }, () => _level, v => _level = v, "Every challenge is worth points: the harder it makes the game, the more it is worth. The draw takes challenges until it gets close to this total, and never goes over it.")
            .Button("Draw my challenges", AtRandom, "Let chance choose for you. If you do not like what comes out, press again and you get something else. A quest you have already chosen stays as it is.")
            .Text(() => _now.Any ? Said(_now) : "The game as it always was, with nothing counted.")
            .Header("Your own mix")
            .Submenu("Quest", QuestLines, "You normally play the whole adventure, until Ganon is beaten. Here you can go for something else: a few goals to reach as fast as you can, a bingo card, or a race against a clock that never stops.")
            .Submenu("Life and healing", LifeLines, "How many hearts Link can have, what can still heal him, and how many times he may fall before it is all over.")
            .Submenu("Fights", FightLines, "How much a hit hurts, how much your sword does in return, and whether Link may carry a shield or wear a better tunic.")
            .Submenu("Supplies", SupplyLines, "Bombs, arrows, magic, shops and rupees: make them rare, and every one of them starts to count.")
            .Submenu("Time and curses", TimeLines, "A clock on the whole game or on each dungeon, hearts that fade away by themselves, and curses that fall on Link when he least expects it.");
        menu.OnClose = () =>
        {
            if (!_begun)
            {
                _left();
                return;
            }
            _settings.Set(Last, _now.Tidy());
            _begin(_now.Copy(), DrawnWith);
        };
        return menu;
    }

    // ---- a code, given or received ---------------------------------------------------------------------------------
    private void FromCode(Challenges trial, int draw)
    {
        _now = trial;
        if (trial.OfTheDay) _day = draw;
        else _chance = draw;
        _entered = Code;
    }

    private string Told() => Code is not { } code ? "Choose a trial, and its code is shown here."
        : code == _entered ? $"{code}: your friend's trial, as it is. Begin the game!"
        : $"{code} is the code of this trial. {(_now.Quest == QuestKind.None ? "Whoever enters it plays with the same challenges." : "Whoever enters it gets the same challenges and the same goals.")}";

    // ---- line by line -----------------------------------------------------------------------------------------------
    private static string Said(Challenges of) => $"Level {of.Level}: {string.Join(", ", of.On().Select(c => char.ToLowerInvariant(c.Name[0]) + c.Name[1..]))}.";
    private string Chosen() => _now.Any ? Said(_now) : "Nothing chosen yet.";

    private ModMenu QuestLines() => new ModMenu("Hero's Trial", "What the trial asks for")
        .Text(Chosen)
        .Choice("What to do", new[]
            {
                (QuestKind.None, "Beat Ganon", "The whole adventure, with the challenges you have chosen."),
                (QuestKind.Goals, "Reach random goals", "A few goals are drawn as the game begins: an item to find, chests to open, enemies to beat, a place to reach... Take them in any order. The trial is won the moment the last one is done."),
                (QuestKind.Bingo, "Win at bingo", "You get a card of 25 goals. Complete a line of five, across, down or from corner to corner, and the trial is won. Choosing the right line is half the game."),
                (QuestKind.Endless, "A quest without end", "You are given one goal at a time while a clock runs down. Each goal you reach gives you more time and brings the next one. See how many you can do before it catches you."),
            }, () => _now.Quest, v => { _now.Quest = v; _now.Tidy(); }, "What you have to do to win the trial.")
        .Choice("How many goals", new[] { (1, "One"), (3, "3"), (5, "5"), (10, "10") }, () => _now.Goals, v => _now.Goals = v,
            "How many goals you have to reach. They are all different: if one of them asks for 10 chests, no other will ask for 25.", () => _now.Quest == QuestKind.Goals)
        .Choice("Chosen from", new[]
            {
                (GoalKind.All, "Everything", "Anything can come up, from a bottle to a boss."),
                (GoalKind.Items, "Items and arms", "Something to find: an item, a sword, a shield, a medallion. Knowing where they are is not enough, you also have to get there."),
                (GoalKind.Treasures, "Treasures", "Chests, rupees, bottles and what you put in them, pieces of heart. More exploring than fighting."),
                (GoalKind.Fights, "Fights", "So many enemies to beat, several in a row without being hit, or the boss of a dungeon."),
                (GoalKind.Story, "The story and the world", "Moments and places of the adventure: climb Death Mountain, bring the old man home, free a maiden..."),
                (GoalKind.Feats, "Odd feats", "Things nobody ever asks of a hero: swim for a minute, or fall into three pits on purpose."),
            }, () => _now.Among, v => _now.Among = v, "What your goals will be about. When there are not enough of that kind, others complete the list.", () => _now.Quest == QuestKind.Goals)
        .Choice("Lines to make", new[] { (1, "One"), (2, "2"), (3, "3"), (5, "5"), (Quest.AllLines.Length, "The whole card") }, () => _now.Lines, v => _now.Lines = v,
            "How many lines of five goals you have to complete, across, down or from corner to corner. Two lines that cross share a goal, so look for them. The whole card means all 25 goals.", () => _now.Quest == QuestKind.Bingo)
        .Choice("How long", new[]
            {
                (1, "Short: the first hours", "Goals you can reach early on, before the Master Sword. Good for an evening."),
                (2, "Medium: up to the Dark World", "Goals that may take you over Death Mountain, to the Master Sword and into the first dungeons of the Dark World."),
                (3, "Long: the whole adventure", "Goals that may lie as far as the last dungeons. You will not do it in one sitting."),
                (0, "Anything", "One goal may be next door and another at the other end of the game. Chance decides."),
            }, () => _now.QuestLength, v => _now.QuestLength = v, "How far into the adventure your goals may take you.", () => _now.Quest is QuestKind.Goals or QuestKind.Bingo)
        .Choice("Time for it", new[] { (0, "No limit"), (30, "30 minutes"), (45, "45 minutes"), (60, "1 hour"), (90, "1 hour and a half"), (120, "2 hours"), (180, "3 hours") }, () => _now.QuestLimit, v => _now.QuestLimit = v,
            "How long you have for the whole quest. When the time is up the trial is lost, even with one goal to go. The pause menu stops the clock, the item menu and the map do not.", () => _now.Quest is QuestKind.Goals or QuestKind.Bingo)
        .Toggle("Quest of the day", () => _now.OfTheDay, on => (_now.OfTheDay, _day) = (on, null),
            "Your goals come from today's date instead of chance, so anyone who makes the same choices today gets the very same ones. Play it with friends and compare your times! New goals every day, at midnight universal time. Its code lets a friend play it another day.", () => _now.Quest != QuestKind.None);

    private ModMenu LifeLines() => new ModMenu("Hero's Trial", "Life and healing")
        .Text(Chosen)
        .Header("Life")
        .Toggle("Bosses leave no heart", () => _now.NoBossHearts || _now.ThreeHearts, on => _now.NoBossHearts = on,
            "When you beat a boss, the heart it leaves behind is empty and gives you nothing. The dungeon still ends as usual, with its pendant or its crystal.", () => !_now.ThreeHearts)
        .Submenu("Bosses that still leave one", Hearts, "Not ready to give them all up? Choose here the bosses whose heart you may still keep.", () => _now.NoBossHearts && !_now.ThreeHearts)
        .Toggle("No pieces of heart", () => _now.PiecesGone, on => _now.NoPieces = on, "The pieces are where they have always been, but they are empty: you can pick them up, they bring you nothing.", () => !_now.ThreeHearts)
        .Toggle("Three hearts, never more", () => _now.ThreeHearts, on => _now.ThreeHearts = on, "You will face Ganon with the three hearts you started with. The bosses' hearts, the pieces of heart and even the Sanctuary's heart are empty.")
        .Toggle("One hit and Link falls", () => _now.OneHit, on => _now.OneHit = on, "Whatever hurts Link brings him down at once, however many hearts he has: an enemy, an arrow, a trap, or a fall into a pit.")
        .Header("Healing")
        .Toggle("No healing at all", () => _now.NoHealing, on => _now.NoHealing = on,
            "What you lose, you do not get back: potions, fairies and the hearts you pick up do nothing for you. Only a new heart container helps, because it comes full. When Link falls and you go on, he has as many hearts as the game usually gives back.")
        .Toggle("No potions", () => _now.NoPotions, on => _now.NoPotions = on, "Potions stay in their bottles, whatever their color. That goes for the green one too, so your magic will have to come from somewhere else.")
        .Toggle("No fairies", () => _now.FairiesGone, on => _now.NoFairies = on, "Fairies no longer heal Link, and the one you keep in a bottle will not save him when he falls.", () => !_now.NoHealing)
        .Toggle("No hearts to pick up", () => _now.HeartsGone, on => _now.NoHearts = on, "Where an enemy, a bush or a pot would have given you a heart, you find a rupee.", () => !_now.NoHealing)
        .Header("Falls")
        .Choice("Lives", new[]
            {
                (0, "As many as needed", "Fall as often as you have to. It is counted, but it never ends the trial."),
                (10, "10", "Enough to learn from your mistakes, not enough to keep making them."),
                (5, "5", "A single dungeon played carelessly can cost you all of them."),
                (3, "3", "Three lives, as in the arcades."),
                (1, "One only", "One life, from the first step to the last. Fall once, and it is over."),
            }, () => _now.Lives, v => _now.Lives = v,
            "How many times Link may fall in the whole game. When the last life is gone the trial is lost and its game file is locked: it only shows your figures. With several players the lives are shared, and whoever falls on the last one watches the others until the end.");

    private ModMenu FightLines() => new ModMenu("Hero's Trial", "Fights")
        .Text(Chosen)
        .Choice("Damage taken", new[]
            {
                (1, "As in the game", "Nothing changes."),
                (2, "Twice", "Every hit costs twice as many hearts, so a better tunic is suddenly worth a long detour."),
                (4, "Four times", "With only a few hearts, one mistake is often enough to end it."),
            }, () => _now.Damage, v => _now.Damage = v, "How much it hurts when Link is hit.", () => !_now.OneHit)
        .Toggle("Tough enemies", () => _now.ToughEnemies, on => _now.ToughEnemies = on, "Your sword and your hammer do half their usual damage, to bosses too. Arrows, bombs and magic are as strong as ever: this is the time to use them.")
        .Toggle("Blunt sword", () => _now.BluntSword, on => _now.BluntSword = on,
            "Your sword no longer hurts anyone. You will fight with everything else: the bow, the bombs, the rods, the hammer. It still cuts grass, and it still works on Moldorm and Agahnim so that you are never stuck. Ganon can be fought with the hammer.")
        .Toggle("Flawless against bosses", () => _now.PerfectBosses || _now.OneHit, on => _now.PerfectBosses = on, "As long as a boss is in the room, a single hit brings Link down. Everywhere else he is hurt as usual.", () => !_now.OneHit)
        .Toggle("Deadly pits", () => _now.DeadlyPits || _now.OneHit, on => _now.DeadlyPits = on, "A pit that would normally cost you some health kills Link. The holes that only drop you to the floor below are as safe as before.", () => !_now.OneHit)
        .Toggle("No shield", () => _now.NoShield, on => _now.NoShield = on, "Link goes without a shield from beginning to end. Arrows, stones and beams have to be dodged.")
        .Toggle("No blue or red mail", () => _now.NoMail, on => _now.NoMail = on, "Link keeps his green tunic until the end, so the enemies of the last dungeons hit very hard.");

    private ModMenu SupplyLines() => new ModMenu("Hero's Trial", "Supplies")
        .Text(Chosen)
        .Toggle("Few bombs", () => _now.FewBombs, on => _now.FewBombs = on, "You carry five bombs at most, and find them half as often. Always keep one for the next cracked wall.")
        .Toggle("Few arrows", () => _now.FewArrows, on => _now.FewArrows = on, "You carry ten arrows at most, and find them half as often. Take the time to aim.")
        .Toggle("Little magic", () => _now.LittleMagic, on => _now.LittleMagic = on, "Magic jars turn up half as often, and a potion only fills half of your meter. Think twice before you use a rod or a medallion.")
        .Toggle("Empty shops", () => _now.EmptyShops, on => _now.EmptyShops = on, "The shopkeepers have nothing left to sell. The witch, the bomb shop and Zora still do business.")
        .Choice("Each hit costs", new[] { (0, "Nothing"), (10, "10 rupees"), (20, "20 rupees"), (50, "50 rupees") }, () => _now.Toll, v => _now.Toll = v, "Every time Link is hurt he also loses some rupees, as long as he has any. Saving up for something expensive becomes a challenge of its own.");

    private ModMenu TimeLines() => new ModMenu("Hero's Trial", "Time and curses")
        .Text(Chosen)
        .Header("Time")
        .Choice("The whole game", new[]
            {
                (0, "No limit", "Take all the time you want."),
                (480, "8 hours", "No need to rush, if you know where you are going."),
                (360, "6 hours", "Little time to get lost."),
                (300, "5 hours", "You had better know the order of the dungeons."),
                (240, "4 hours", "From one dungeon straight to the next."),
                (180, "3 hours", "For players who know the way by heart."),
                (120, "2 hours", "For those who already race through this game."),
            }, () => _now.GameLimit, v => _now.GameLimit = v,
            "How long you have to beat Ganon. When the time is up, the trial is lost. The pause menu stops the clock, the item menu and the map do not.", () => _now.Quest == QuestKind.None)
        .Choice("Each dungeon", new[] { (0, "No limit"), (30, "30 minutes"), (20, "20 minutes"), (15, "15 minutes"), (10, "10 minutes") }, () => _now.DungeonLimit, v => _now.DungeonLimit = v,
            "How long you have in each dungeon. When the time is up Link falls and the clock of that dungeon starts again, but the doors and chests you opened stay open. Going outside stops the clock: it goes on from there when you come back.", () => _now.Quest != QuestKind.Endless)
        .Choice("Hearts ebb away", new[] { (0, "Never"), (5, "Half a heart every 5 minutes"), (3, "Half a heart every 3 minutes"), (1, "Half a heart every minute") }, () => _now.Ebb, v => _now.Ebb = v,
            "Link slowly loses his hearts by himself, even when nothing touches him. It always leaves him the last one.")
        .Header("Curses")
        .Choice("A curse falls", new[] { (0, "Never"), (10, "Every 10 minutes"), (5, "Every 5 minutes"), (3, "Every 3 minutes") }, () => _now.Curses, v => _now.Curses = v,
            "Every so often, Link is cursed for 45 seconds. There are seven curses and you never know which one is next: slow steps, hits that hurt twice as much, faster enemies, darkness, left and right the wrong way round, items that do not work, or a sword that hurts nobody.")
        .Choice("One that never lifts", new[] { Curse.None, Curse.Night, Curse.HeavyFeet, Curse.SwiftFoes, Curse.Mirrored }.Select(c => (c, c == Curse.None ? "None" : Curses.NameOf(c), c switch
            {
                Curse.Night => "You only see what is close to Link. The rest of the world is black, in the open air too.",
                Curse.HeavyFeet => "Link walks a third slower. Getting away from anything takes some planning.",
                Curse.SwiftFoes => "Enemies move half as fast again as they used to, so what you know of them is no longer quite true.",
                Curse.Mirrored => "Left is right and up is down. You get used to it, until the day you panic.",
                _ => "No curse that stays.",
            })).ToArray(), () => _now.Forever, v => _now.Forever = v, "A curse that is there from the first minute to the last.");

    // The other lines drawn at random, one after the other, as long as they fit in the level asked for.
    private static readonly Action<Challenges>[] s_lines =
    {
        c => c.NoBossHearts = true, c => c.NoPieces = true, c => c.ThreeHearts = true, c => c.OneHit = true, c => c.NoPotions = true, c => c.NoFairies = true, c => c.NoHearts = true, c => c.NoHealing = true,
        c => c.Lives = 10, c => c.Lives = 5, c => c.Lives = 3, c => c.Lives = 1, c => c.Damage = 2, c => c.Damage = 4, c => c.ToughEnemies = true, c => c.BluntSword = true, c => c.PerfectBosses = true, c => c.DeadlyPits = true,
        c => c.NoShield = true, c => c.NoMail = true, c => c.FewBombs = true, c => c.FewArrows = true, c => c.LittleMagic = true, c => c.EmptyShops = true, c => c.Toll = 20, c => c.Toll = 50,
        c => c.DungeonLimit = 30, c => c.DungeonLimit = 20, c => c.Curses = 10, c => c.Curses = 5, c => c.Ebb = 5, c => c.Ebb = 3,
        c => c.Forever = Curse.Night, c => c.Forever = Curse.HeavyFeet, c => c.Forever = Curse.SwiftFoes, c => c.Forever = Curse.Mirrored,
    };

    private void AtRandom()
    {
        var drawn = new Challenges { Quest = _now.Quest, Goals = _now.Goals, Lines = _now.Lines, QuestLength = _now.QuestLength, Among = _now.Among, OfTheDay = _now.OfTheDay, QuestLimit = _now.QuestLimit };
        int quest = drawn.Level;
        var lines = s_lines.ToArray();
        Random.Shared.Shuffle(lines);
        foreach (var line in lines)
        {
            var more = drawn.Copy();
            line(more);
            more.Tidy();
            // (a line that only changes another one, or adds nothing beside what is drawn already, is left out)
            if (more.Level - quest <= _level && more.Level > drawn.Level && more.On().Count() > drawn.On().Count())
                drawn = more;
        }
        _now = drawn;
    }

    private void Take(string mode)
    {
        if (Challenges.Modes.FirstOrDefault(m => m.Name == mode).Set is { } set)
            (_now, _day) = (set.Copy(), null);
    }

    private ModMenu Hearts()
    {
        var menu = new ModMenu("Hero's Trial", "Which bosses still leave a heart")
            .Text(() => $"Hearts you can have in the whole game: {(_now.NoPieces ? 4 : 10) + Bosses.All.Count(b => _now.KeptHearts.Contains(b.Dungeon.ToString()))}");
        void Line(string key, string name, string help) => menu.Toggle(name, () => _now.KeptHearts.Contains(key), on =>
        {
            // (in the story's order, so that two choices alike are the same)
            var kept = _now.KeptHearts.Where(k => k != key).Concat(on ? new[] { key } : Array.Empty<string>()).ToHashSet();
            _now.KeptHearts = Bosses.Keys.Where(kept.Contains).ToList();
        }, help);
        foreach (var (dungeon, boss, place) in Bosses.All)
            Line(dungeon.ToString(), boss, $"The boss of {(place.EndsWith("Palace") || place.StartsWith("Tower") || place.StartsWith("Palace") ? "the " : "")}{place}. On, its heart is full and yours to keep. Off, it is empty.");
        Line(Bosses.Others, "Bosses of other mods", "The bosses that other mods bring into the game, when they leave a heart behind. On, you may keep it. Off, it is empty.");
        return menu;
    }
}

/// <summary>The mod's page in the options: the trial of this game, the past ones, what shows on the screen.</summary>
internal static class TrialPage
{
    public static ModMenu Build(Trial trial, ModSettings settings)
    {
        var menu = new ModMenu("Hero's Trial", trial.Joined ? "The host's challenges" : "This game's trial, and the past ones");
        var rules = trial.Joined ? trial.Rules : trial.Run?.Challenges;
        if (rules is not { Any: true })
            menu.Text(trial.Joined ? "The host plays without a trial." : "No trial in this game. The challenges are chosen as a new game file begins, then sealed.");
        else
        {
            if (!trial.Joined)
                menu.Screen("The figures so far", () => Game.Ui.Screens.Open(new ResultPage(new[] { trial.Run })), "Everything that has been counted since this game began: time, falls, enemies, bosses, rupees, and your score so far.");
            if (trial.Playing is { Quest: not null } questing)
                menu.Screen(QuestDrawing.Title(questing.Quest), () => Game.Ui.Screens.Open(new QuestScreen(questing)), "Your goals: the ones that are done, and the ones still to do. You also find them in the item menu, with L and R.");
            menu.Header($"{rules.Mode}, level {rules.Level}");
            if (!trial.Joined && trial.Run.Code is { } code)
                menu.Entry("Code", () => code, "A friend who enters it as a new game begins gets the same challenges and, if there is a quest, the same goals.")
                    .Button("Copy the code", () => Game.Ui.ClipboardText = code, "The code goes to the clipboard, ready to be pasted in a message.");
            foreach (var (name, points) in rules.On())
                menu.Entry(name, () => $"+{points}", "This rule is sealed: it holds until the end of the game. The number beside it is what it adds to the level of your trial. The higher the level, the more your score is worth.");
        }
        menu.Header("Past trials");
        var past = trial.History;
        if (past.Count == 0)
            menu.Text("None yet. A trial comes here once it is won or lost.");
        for (int i = 0; i < past.Count; i++)
        {
            int at = i;
            var run = past[i];
            menu.Screen($"{(run.State == RunState.Won ? "Won" : "Lost")}: {run.Challenges.Mode}, {run.Score}", () => Game.Ui.Screens.Open(new ResultPage(past, at)),
                $"{run.Hero}, {run.Ended:d}, {Run.Time(run.Frames)}." + (run.State == RunState.Lost ? $" Lost to {run.Cause}, {run.Place}." : ""));
        }
        return menu.Header("On the screen")
            .Toggle("Show the trial", () => settings.Get(TrialHud.Setting, true), on => settings.Set(TrialHud.Setting, on),
                "Shows your lives, your clocks, your goals and the curse of the moment while you play. To put it somewhere else, open Options and choose Move the HUD.")
            .Submenu("Bingo card", () => BingoCard.Page(settings), "The card of 25 goals, small or large, in a corner of the screen while you play. Not shown until you ask for it.");
    }
}
