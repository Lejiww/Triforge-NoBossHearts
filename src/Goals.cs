using Triforge.Api;

namespace HerosTrial;

/// <summary>What a goal is about.</summary>
public enum GoalKind { All, Items, Treasures, Fights, Story, Feats }

/// <summary>
/// One thing a quest may ask for. <see cref="Minutes"/> is about when a player at ease comes to it in a new game: what makes a quest
/// short or long, what the quest without end gives for it, and what it is worth. <see cref="Brief"/> says it in two or three words, its figures beside it.
/// </summary>
internal sealed record Goal(string Id, GoalKind Kind, int Minutes, string Name, string Brief, int Target, Func<Run, int> Now)
{
    /// <summary>Counted from the moment it is asked for, not from the game's beginning.</summary>
    public bool SinceAsked { get; init; }
    /// <summary>Not asked for with these challenges: they take it away.</summary>
    public Func<Challenges, bool> Gone { get; init; }

    /// <summary>The minutes of Zelda's rescue: behind him already where a trial begins after it.</summary>
    public const int Rescue = 12;

    public int Length => Minutes <= 75 ? 1 : Minutes <= 200 ? 2 : 3;
    /// <summary>Two of the same family ask for more or less of the same thing.</summary>
    public string Family => Id.Split(':')[0];
}

/// <summary>All that a quest may ask for. To add one: a line here, nothing else.</summary>
internal static class Goals
{
    public static readonly Goal[] All = Make().ToArray();
    private static readonly Dictionary<string, Goal> s_byId = All.ToDictionary(g => g.Id);
    public static Goal Find(string id) => s_byId.GetValueOrDefault(id);

    private static int Level(ItemId item) => Game.Items[item].Level;
    private static int Level(Equipment gear) => Game.Items[gear].OwnedLevel;
    private static int Bottles(params BottleContent[] of) => Game.Items.Bottles.Count(b => of.Length == 0 ? b.Content != BottleContent.None : of.Contains(b.Content));
    private static int Bits(int of) => System.Numerics.BitOperations.PopCount((uint)of);
    private static int If(bool yes) => yes ? 1 : 0;
    private static bool IsAt(params AreaId[] at) => !Game.World.IsIndoors && at.Contains(Game.World.OverworldArea);

    private static IEnumerable<Goal> Make()
    {
        // ---- items and arms
        Goal Item(string id, int minutes, string name, Func<int> level, int from = 1) => new(id, GoalKind.Items, minutes, "Find the " + name, char.ToUpperInvariant(name[0]) + name[1..], 1, _ => If(level() >= from));
        yield return Item("boomerang", 12, "boomerang", () => Level(ItemId.Boomerang));
        yield return Item("bow", 35, "bow", () => Level(ItemId.Bow));
        yield return Item("net", 35, "bug-catching net", () => Level(ItemId.BugNet));
        yield return Item("icerod", 35, "ice rod", () => Level(ItemId.IceRod));
        yield return Item("powder", 45, "magic powder", () => Level(ItemId.Mushroom), 2);
        yield return Item("boots", 50, "Pegasus boots", () => Level(Equipment.Boots));
        yield return Item("book", 55, "Book of Mudora", () => Level(ItemId.Book));
        yield return Item("flippers", 60, "flippers", () => Level(Equipment.Flippers));
        yield return Item("glove", 65, "power glove", () => Level(Equipment.Gloves));
        yield return Item("mirror", 80, "magic mirror", () => Level(ItemId.Mirror));
        yield return Item("pearl", 105, "moon pearl", () => Level(Equipment.MoonPearl));
        yield return Item("sword:2", 125, "Master Sword", () => Level(Equipment.Sword), 2);
        yield return Item("ether", 130, "Ether medallion", () => Level(ItemId.Ether));
        yield return Item("shield:2", 150, "fire shield", () => Level(Equipment.Shield), 2) with { Gone = c => c.NoShield || c.EmptyShops };
        yield return Item("bombos", 170, "Bombos medallion", () => Level(ItemId.Bombos));
        yield return Item("hammer", 175, "magic hammer", () => Level(ItemId.Hammer));
        yield return Item("quake", 180, "Quake medallion", () => Level(ItemId.Quake));
        yield return Item("flute", 185, "flute", () => Level(ItemId.Flute), 2);
        yield return Item("hookshot", 215, "hookshot", () => Level(ItemId.Hookshot));
        yield return Item("firerod", 240, "fire rod", () => Level(ItemId.FireRod));
        yield return Item("mitt", 290, "Titan's mitt", () => Level(Equipment.Gloves), 2);
        yield return Item("byrna", 300, "cane of Byrna", () => Level(ItemId.CaneOfByrna));
        yield return Item("cape", 310, "magic cape", () => Level(ItemId.Cape));
        yield return Item("sword:3", 320, "tempered sword", () => Level(Equipment.Sword), 3);
        yield return Item("mail:1", 330, "blue mail", () => Level(Equipment.Armor)) with { Gone = c => c.NoMail };
        yield return Item("somaria", 360, "cane of Somaria", () => Level(ItemId.CaneOfSomaria));
        yield return Item("shield:3", 390, "mirror shield", () => Level(Equipment.Shield), 3) with { Gone = c => c.NoShield };
        yield return Item("sword:4", 400, "golden sword", () => Level(Equipment.Sword), 4);
        yield return Item("silver", 405, "silver arrows", () => Level(ItemId.Bow), 3);
        yield return Item("mail:2", 430, "red mail", () => Level(Equipment.Armor), 2) with { Gone = c => c.NoMail };

        // ---- treasures
        Goal Treasure(string id, int minutes, string name, string brief, int target, Func<Run, int> now) => new(id, GoalKind.Treasures, minutes, name, brief, target, now);
        foreach (var (n, minutes) in new[] { (10, 20), (25, 90), (60, 240) })
            yield return Treasure($"chests:{n}", minutes, $"Open {n} chests", "Chests", n, r => r.Chests);
        foreach (var (n, minutes) in new[] { (2, 35), (6, 130), (12, 260) })
            yield return Treasure($"pieces:{n}", minutes, $"Find {n} pieces of heart", "Pieces of heart", n, r => r.Pieces) with { Gone = c => c.PiecesGone };
        foreach (var (n, minutes) in new[] { (300, 25), (600, 100), (999, 210) })
            yield return Treasure($"purse:{n}", minutes, $"Have {n} rupees at once", "Rupees at once", n, _ => Game.Link.Rupees);
        foreach (var (n, minutes) in new[] { (200, 35), (700, 110) })
            yield return Treasure($"spend:{n}", minutes, $"Spend {n} rupees", "Rupees spent", n, r => r.RupeesSpent) with { SinceAsked = true };
        foreach (var (n, minutes) in new[] { (1, 25), (2, 60), (4, 280) })
            yield return Treasure($"bottles:{n}", minutes, n == 1 ? "Find a bottle" : $"Have {n} bottles", n == 1 ? "A bottle" : "Bottles", n, _ => Bottles());
        yield return Treasure("fairy", 40, "Keep a fairy in a bottle", "Bottled fairy", 1, _ => Bottles(BottleContent.Fairy)) with { Gone = c => c.FairiesGone };
        yield return Treasure("bee", 40, "Catch a bee", "Bottled bee", 1, _ => Bottles(BottleContent.Bee, BottleContent.GoodBee));
        yield return Treasure("goodbee", 90, "Catch the good bee", "Good bee", 1, _ => Bottles(BottleContent.GoodBee));
        yield return Treasure("redpotion", 35, "Carry a red potion", "Red potion", 1, _ => Bottles(BottleContent.RedPotion));
        yield return Treasure("bluepotion", 90, "Carry a blue potion", "Blue potion", 1, _ => Bottles(BottleContent.BluePotion));
        yield return Treasure("bombs", 25, "Carry 10 bombs", "Bombs", 10, _ => Game.Link.Bombs) with { Gone = c => c.FewBombs };
        yield return Treasure("arrows", 45, "Carry 30 arrows", "Arrows", 30, _ => Level(ItemId.Bow) > 0 ? Game.Link.Arrows : 0) with { Gone = c => c.FewArrows };
        foreach (var (n, minutes) in new[] { (5, 50), (8, 150) })
            yield return Treasure($"hearts:{n}", minutes, $"Have {n} hearts", "Hearts", n, _ => Game.Link.MaxHealth / 8) with { Gone = c => c.ThreeHearts || c.NoBossHearts || c.NoPieces };

        // ---- fights
        Goal Fight(string id, int minutes, string name, string brief, int target, Func<Run, int> now) => new(id, GoalKind.Fights, minutes, name, brief, target, now);
        foreach (var (n, minutes) in new[] { (30, 12), (100, 80), (250, 210) })
            yield return Fight($"enemies:{n}", minutes, $"Beat {n} enemies", "Enemies", n, r => r.Enemies) with { SinceAsked = true };
        foreach (var (n, minutes) in new[] { (10, 15), (25, 90), (50, 220) })
            yield return Fight($"unhurt:{n}", minutes, $"Beat {n} enemies in a row, unhurt", "In a row, unhurt", n, r => r.Streak);
        foreach (var (dungeon, minutes) in new[] { (DungeonId.EasternPalace, 45), (DungeonId.DesertPalace, 75), (DungeonId.TowerOfHera, 110), (DungeonId.PalaceOfDarkness, 190), (DungeonId.SwampPalace, 230),
            (DungeonId.SkullWoods, 260), (DungeonId.ThievesTown, 300), (DungeonId.IcePalace, 340), (DungeonId.MiseryMire, 370), (DungeonId.TurtleRock, 410) })
        {
            string place = Bosses.All.First(b => b.Dungeon == dungeon).Place;
            yield return Fight("boss." + dungeon, minutes, $"Beat the boss of {(place.EndsWith("Palace") || place.StartsWith("Tower") || place.StartsWith("Palace") ? "the " : "")}{place}", "Boss: " + place, 1,
                r => If(r.Dungeons.Exists(d => d.Name == Game.World.Dungeons[dungeon].Name && d.Done)));
        }
        foreach (var (n, minutes) in new[] { (2, 75), (4, 190), (7, 300) })
            yield return Fight($"bosses:{n}", minutes, $"Beat {n} bosses", "Bosses", n, r => r.Bosses.Count);
        yield return Fight("agahnim", 150, "Beat Agahnim in the castle's tower", "Agahnim", 1, _ => If(Game.Story.Progress >= StoryProgress.AgahnimBeaten));

        // ---- the story and the world
        Goal Story(string id, int minutes, string name, string brief, Func<int> now, int target = 1) => new(id, GoalKind.Story, minutes, name, brief, target, _ => now());
        yield return Story("zelda", 15, "Bring Zelda to the Sanctuary", "Zelda safe", () => If(Game.Story.Progress >= StoryProgress.ZeldaRescued));
        yield return Story("pendants:1", 45, "Win a pendant", "A pendant", () => Bits(Game.Memory.link_which_pendants & 7));
        yield return Story("zora", 50, "Reach Zora's Domain", "Zora's Domain", () => If(IsAt(AreaId.ZorasDomain, AreaId.ZorasDomainNE, AreaId.ZorasDomainSW, AreaId.ZorasDomainSE)));
        yield return Story("mountain", 75, "Climb Death Mountain", "Death Mountain", () => If(!Game.World.IsDarkWorld && IsAt(AreaId.DeathMountainWest, AreaId.DeathMountainWestNE, AreaId.DeathMountainWestSW, AreaId.DeathMountainWestSE)));
        yield return Story("rabbit", 95, "Become a rabbit", "Rabbit", () => If(Game.Link.IsBunny));
        yield return Story("dark", 100, "Set foot in the Dark World", "Dark World", () => If(!Game.World.IsIndoors && Game.World.IsDarkWorld));
        yield return Story("pendants:3", 115, "Win the three pendants", "Pendants", () => Bits(Game.Memory.link_which_pendants & 7), 3);
        yield return Story("pyramid", 155, "Stand on the Pyramid", "The Pyramid", () => If(IsAt(AreaId.Pyramid, AreaId.PyramidNE)));
        yield return Story("kiki", 160, "Have Kiki follow you", "Kiki", () => If(Game.Link.Follower == Follower.Kiki));
        yield return Story("crystals:1", 190, "Free a maiden", "A maiden", () => Bits(Game.Memory.link_has_crystals & 0x7f));
        yield return Story("crystals:4", 300, "Free 4 maidens", "Maidens", () => Bits(Game.Memory.link_has_crystals & 0x7f), 4);
        yield return Story("smith", 310, "Bring the smith his partner back", "The smiths", () => If((Game.Story.SideQuests & SideQuests.SmithRescued) != 0));
        yield return Story("crystals:7", 420, "Free the 7 maidens", "Maidens", () => Bits(Game.Memory.link_has_crystals & 0x7f), 7);

        // ---- odd feats
        Goal Feat(string id, int minutes, string name, string brief, int target, Func<Run, int> now) => new(id, GoalKind.Feats, minutes, name, brief, target, now) { SinceAsked = true };
        yield return Feat("use", 25, "Use your items 30 times", "Items used", 30, r => r.Items);
        yield return Feat("pits", 45, "Fall into 3 pits", "Pits", 3, r => r.Pits) with { Gone = c => c.OneHit || c.DeadlyPits || c.NoHealing };
        yield return Feat("swim", 65, "Swim for a minute", "Seconds swum", 60, r => r.Swum / 60);
        yield return Feat("dash", 55, "Dash for 30 seconds in all", "Seconds dashed", 30, r => r.Dashed / 60);
        yield return Feat("walk", 20, "Play 10 minutes unhurt", "Minutes unhurt", 10, r => r.Unhurt / 3600) with { SinceAsked = false };
    }
}
