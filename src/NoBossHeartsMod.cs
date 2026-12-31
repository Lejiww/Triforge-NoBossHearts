using Triforge.Api;

namespace NoBossHearts;

/// <summary>
/// A challenge: the bosses leave an empty heart, and Link's hearts stay as they are. Its page says which bosses still
/// leave a heart container, one by one or all at once; none does at first.
/// The empty heart lies where the container would, and taking it ends the dungeon in the same way: the pendant or the
/// crystal falls as always. The Sanctuary's heart container and the pieces of heart are untouched: ten hearts at most
/// with no boss's, twenty with all of them.
/// </summary>
public sealed class NoBossHeartsMod : Mod
{
    public override string Id => "NoBossHearts";
    public override string Name => "No boss hearts";
    public override Version Version => new(1, 0, 0);
    public override string Author => "Triforge";
    public override string Website => "https://github.com/Lejiww/Triforge-NoBossHearts";
    public override string Description =>
        "A challenge: the bosses give no heart any more. They leave an empty one, and the dungeon ends as always. " +
        "Ten hearts at most, in place of twenty. Choose which bosses still give theirs, one by one or all at once.";

    // The bosses that leave a heart container, by their dungeon (another boss may be there: a randomizer's), in the
    // order of the story.
    private static readonly (DungeonId Dungeon, string Boss, string Place)[] kBosses =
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
    private const int kHeartsWithout = 10;   // 3 at first, the Sanctuary's, 6 made of the 24 pieces
    private const string kOthers = "Others";

    private ModSettings _settings;
    private ModImage _empty;
    private string[] _server;   // those of the game joined, while playing in another player's

    private static string KeyOf(DungeonId? dungeon) =>
        dungeon is { } d && kBosses.Any(b => b.Dungeon == d) ? d.ToString() : kOthers;

    private static IEnumerable<string> Keys => kBosses.Select(b => b.Dungeon.ToString()).Append(kOthers);

    // This player's choices, then what counts now: the host's in their game.
    private bool Chosen(string key) => _settings.Get("Heart." + key, false);
    private void Choose(string key, bool heart) => _settings.Set("Heart." + key, heart);
    private bool LeavesHeart(string key) => _server?.Contains(key) ?? Chosen(key);

    // The server decides: everybody in a game plays the same challenge, the host's.
    public override void LoadServer(ModServer server) => server.Share("hearts", () => Keys.Where(Chosen).ToArray());

    public override void Load(ModContext ctx)
    {
        _settings = ctx.Settings;
        _empty = ctx.LoadImage("Content/empty-heart.png");
        ctx.AddMenu("Which bosses leave a heart", BuildMenu);
        ctx.Server.OnShared<string[]>("hearts", kept => _server = ctx.Server.IsRemote ? kept : null);
        // After the other mods: what one of them already put in the heart's place (a randomizer's item) stays.
        Game.Events.Player.ItemGiving.Subscribe(Giving, HandlerOrder.Last);
    }

    // Once every mod is loaded: a mod that shows its own items lying there (a randomizer) is asked first.
    public override void PostLoad(ModContext ctx)
    {
        var others = Game.Items.Looks.StandingPicture;
        Game.Items.Looks.StandingPicture = (source, item) =>
            others?.Invoke(source, item) ?? (IsLeftEmpty(source, item) ? _empty : null);
    }

    private void Giving(ItemGivingArgs e)
    {
        if (!IsLeftEmpty(e.Source, e.Original))
            return;
        if (e.Item != e.Original || e.ModItem != null || e.Picture != null || e.PicturePhoto != null)
            return;   // another mod's gift
        e.Picture = _empty;
        e.GivesNothing = true;   // it rises above Link, as the container would, and nothing is given
    }

    // The heart container of a boss that gives none: never the Sanctuary's, nor one found in a chest.
    private bool IsLeftEmpty(ItemSource source, ReceiptId item) =>
        item == ReceiptId.BossHeartContainer && source.SpriteType == SpriteId.HeartContainer && !LeavesHeart(KeyOf(source.Dungeon?.Id));

    private ModMenu BuildMenu()
    {
        bool Mine() => _server == null;
        var menu = new ModMenu("No boss hearts", "Which bosses leave a heart")
            .Text(() => Mine() ? $"Hearts you can have in the whole game: {kHeartsWithout + kBosses.Count(b => LeavesHeart(b.Dungeon.ToString()))}"
                : "You play in another player's game: it is as the host has chosen.")
            .Button("No boss leaves a heart", () => ChooseAll(false), "Every boss at once: they all leave an empty heart. Ten hearts at most.", Mine)
            .Button("Every boss leaves a heart", () => ChooseAll(true), "Every boss at once, as in the original game: twenty hearts at most.", Mine)
            .Header("One by one");
        foreach (var (dungeon, boss, place) in kBosses)
        {
            string key = dungeon.ToString();
            menu.Toggle(boss, () => LeavesHeart(key), on => Choose(key, on),
                $"{place}. On: the boss leaves its heart container. Off: an empty heart, and the dungeon ends as always. The hearts you already have stay.", Mine);
        }
        return menu.Toggle("Bosses of other mods", () => LeavesHeart(kOthers), on => Choose(kOthers, on),
            "The bosses that other mods add to the game, when they leave a heart container.", Mine);
    }

    private void ChooseAll(bool heart)
    {
        foreach (string key in Keys)
            Choose(key, heart);
    }
}
