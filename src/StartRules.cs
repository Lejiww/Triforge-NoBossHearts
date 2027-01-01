using System.Text.RegularExpressions;
using Triforge.Api;

namespace HerosTrial;

/// <summary>
/// How a trial begins in the original game: the first night is over, Zelda is safe at the Sanctuary, and what the uncle gave
/// waits in a second chest of Link's house. He starts from home until he has set foot in the Sanctuary once; from then on the
/// game asks where to start from, as it always did.
/// </summary>
internal sealed class StartRules
{
    // the game's starting points: the house, the Sanctuary, and the mountain's cave for whoever has the mirror
    private const int House = 0, LastOfTheRescue = 4, Cave = 6;
    private const int CastleDoorOpen = 0x20, Quadrants = 15, SwordChest = 1, ChestX = 52, LampX = 56, ChestY = 54;   // (on the left of the lamp's, a step between them)

    private readonly Trial _trial;
    private bool _on, _cave, _chest, _housesOwn;   // (the house was the game's own before the chest)
    private string _question;                      // the three places as they were asked
    private int _sayIn;
    private readonly Message _found, _foundSword;

    /// <summary>In another player's game: theirs began that way.</summary>
    public bool Hosts { get; set; }

    public StartRules(Trial trial)
    {
        _trial = trial;
        // Another game or another moment comes: its own start is put in place by whoever has one (a randomizer), on the game's, not on this one's.
        Game.Events.Game.FileStarted.Subscribe(_ => Set(false), HandlerOrder.First);
        Game.Events.Game.StateLoaded.Subscribe(_ => Set(false), HandlerOrder.First);
        _mantle = game => game || Game.Story.Progress >= StoryProgress.ZeldaRescued && Game.Items[ItemId.Lamp].Has;
        Game.Events.World.StartingPointLoading.Subscribe(e =>
        {
            if (_on && !KnowsSanctuary && !OthersMenu && e.Point is > House and <= LastOfTheRescue)
                Game.Story.StartingPoint = House;   // (the old man brought home and the castle's mantle move it too)
        });
        _found = Said("You found your uncle's\nsword and shield! Hyrule\nis counting on you.");
        _foundSword = Said("You found your uncle's\nsword! Hyrule is counting\non you.");
        Game.Events.World.ChestOpened.Subscribe(e =>
        {
            if (_on && Game.World.Room == RoomId.LinksHouse && e.Index == SwordChest)
                (_trial.Rules.NoShield ? _foundSword : _found)?.Show();
        });
    }

    // (a game data whose letters cannot write it goes without)
    private static Message Said(string text)
    {
        try { return Game.Texts.Add(text); }
        catch (FormatException) { return null; }
    }

    /// <summary>
    /// A new file of the original game, in Link's bed: no other mod (a randomizer) has a start of its own in it, nor is it another game.
    /// </summary>
    public static bool Fits(string othersChapter) =>
        othersChapter == null && Game.Edition.Code is not ("pw" or "pr") && Game.Story.Progress == StoryProgress.Start && Game.Story.RuleHolds(StoryRule.Intro)
        && Game.World.IsIndoors && Game.World.Room == RoomId.LinksHouse && IsTheHouse(Game.World.Rooms[RoomId.LinksHouse].Definition);

    // The house as the game has it, the lamp's chest and no other: a changed game (a patch, a mod) may have put anything where the second one goes.
    private static bool IsTheHouse(RoomDefinition house) =>
        house.Chests.Count == 1 && house.Chests[0].Item == ReceiptId.Lamp && house.Objects[0].Contains(RoomObject.Chest(LampX, ChestY));

    /// <summary>The story where the rescue leaves it: nothing of it is left to do, and nobody waits in the castle's passage.</summary>
    public static void TellStory()
    {
        Game.Story.Progress = StoryProgress.ZeldaRescued;
        Game.Story.Flags |= StoryFlags.UncleLeftHouse | StoryFlags.UncleGiftTaken | StoryFlags.ZeldaAtSanctuary;
        Game.Story.MapMarker = MapMarker.Kakariko;
        Game.Story.StartingPoint = House;
        Game.World.Areas[AreaId.HyruleCastle].Flags |= CastleDoorOpen;
    }

    private static bool KnowsSanctuary => (Game.World.Rooms[RoomId.Sanctuary].Flags & Quadrants) != 0;
    private static bool HasMirror => Game.Items[ItemId.Mirror].Level == 2;

    /// <summary>The rules are those of another game now: this start's, or the game's own again.</summary>
    public void Apply()
    {
        Set(_trial.Joined ? Hosts : _trial.Run?.ZeldaSafe == true);
        Ask();
    }

    private void Set(bool on)
    {
        if (on != _on)
        {
            _on = on;
            // at home until the Sanctuary is known; the mirror's third place, the cave, is offered all the same, and another mod's place too
            Game.Story.SetRule(StoryRule.SpawnMenu, on ? () => Game.Story.OriginalRuleHolds(StoryRule.SpawnMenu) && (KnowsSanctuary || HasMirror || OthersMenu) : null);
            // the way behind the throne opened for Zelda only: without her, what is beyond it would be lost
            if (on) (_othersMantle, Game.Rules.World.MantleMoves) = (Game.Rules.World.MantleMoves, _mantle);
            else if (Game.Rules.World.MantleMoves == _mantle) Game.Rules.World.MantleMoves = _othersMantle;
            var question = Game.Texts[MessageId.StartPlaceChoiceThree];
            if (on)
            {
                string whole = _question = question.Text, without = WithoutSanctuary(whole);
                question.SetText(() => _cave ? without : whole);
            }
            else if (question.Text == (_cave ? WithoutSanctuary(_question) : _question))
                question.Reset();
            if (on) AddChest();
            else TakeChest();
        }
        if (!on)
            Ask();
    }

    private readonly Func<bool, bool> _mantle;
    private Func<bool, bool> _othersMantle;

    private static readonly RoomObject s_chest = RoomObject.Chest(ChestX, ChestY);
    private static readonly RoomChest s_sword = new(ReceiptId.FightersSwordAndShield);

    private void AddChest()
    {
        var home = Game.World.Rooms[RoomId.LinksHouse];
        var house = home.Definition;
        if (_chest || !IsTheHouse(house))
            return;
        (_chest, _housesOwn) = (true, !home.IsChanged);
        house.Objects[0].Add(s_chest);
        house.Chests.Add(s_sword);
        home.Set(house);
    }

    private void TakeChest()
    {
        if (!_chest)
            return;
        _chest = false;
        var home = Game.World.Rooms[RoomId.LinksHouse];
        var house = home.Definition;
        if (_housesOwn)
            home.Reset();
        else if (house.Chests.Remove(s_sword) && house.Objects[0].Remove(s_chest))   // (what another mod changed in the house stays)
            home.Set(house);
    }

    // The question's third place without its second: two places then.
    private void Ask()
    {
        bool cave = _on && !KnowsSanctuary;
        if (cave == _cave)
            return;
        _cave = cave;
        if (!OthersMenu)
            Game.Story.SpawnMenu = cave ? s_twoPlaces : null;
    }

    // Another mod's own list of places (Extended+'s manor): left as it is.
    private static readonly int[] s_twoPlaces = { House, Cave, Cave }, s_gamesPlaces = { House, 1, Cave };
    private static bool OthersMenu => Game.Story.SpawnMenu is var places && !places.SequenceEqual(s_twoPlaces) && !places.SequenceEqual(s_gamesPlaces);

    private static string WithoutSanctuary(string text) => Regex.Replace(text, @"\[2\].*?\[3\](.*?)\[Choose3\]", "[2]$1[Choose2]", RegexOptions.Singleline);

    /// <summary>The trial has just begun that way: said once the house is there.</summary>
    public void Begun() => _sayIn = 100;

    public void Frame()
    {
        Ask();
        if (_sayIn > 0 && Game.World.IsPlaying && --_sayIn == 0 && _on && !Game.World.Rooms[RoomId.LinksHouse].IsChestOpened(SwordChest))
            Notice.Say("Zelda is safe at the Sanctuary", "Your uncle left his sword for you: it is in the second chest.", "start");
    }
}
