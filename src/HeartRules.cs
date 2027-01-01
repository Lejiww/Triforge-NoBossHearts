using Triforge.Api;

namespace HerosTrial;

/// <summary>
/// Link's hearts: the containers and the pieces that give none (an empty heart in their place), and what does not heal any
/// more, whoever would do it: the game or another mod.
/// </summary>
internal sealed class HeartRules
{
    private const int OfHeart = 8, OfFairy = 56;

    private readonly Trial _trial;
    private readonly ModImage _empty;
    private bool _tell;         // his hearts filled for a scene only: said once it is over

    public HeartRules(Trial trial, ModImage empty)
    {
        (_trial, _empty) = (trial, empty);
        // After the other mods: what one of them already put in the heart's place (a randomizer's item) stays.
        Game.Events.Player.ItemGiving.Subscribe(Giving, HandlerOrder.Last);
        Game.Events.Player.Reviving.Subscribe(e => { if (_trial.Rules.FairiesGone) e.Cancel = true; }, HandlerOrder.Last);
        Game.Events.Player.ItemUsing.Subscribe(Using);
        // The last one to speak, so that no other mod gives back what the trial refuses.
        Game.Events.Player.HealthChanging.Subscribe(Healing, HandlerOrder.Last);
    }

    private Challenges Rules => _trial.Rules;

    // ---- containers and pieces --------------------------------------------------------------------------------------
    /// <summary>Once every mod is loaded: a mod that shows its own items lying there (a randomizer) is asked first.</summary>
    public void Show()
    {
        var others = Game.Items.Looks.StandingPicture;
        Game.Items.Looks.StandingPicture = (source, item) => others?.Invoke(source, item) ?? (IsLeftEmpty(source, item) ? _empty : null);
    }

    private void Giving(ItemGivingArgs e)
    {
        if (!IsLeftEmpty(e.Source, e.Original))
            return;
        if (e.Item != e.Original || e.ModItem != null || e.Picture != null || e.PicturePhoto != null)
            return;   // another mod's gift
        e.Picture = _empty;
        e.GivesNothing = true;   // it rises above Link, as the heart would, and nothing is given
    }

    private bool IsLeftEmpty(ItemSource source, ReceiptId item) => item switch
    {
        ReceiptId.PieceOfHeart => Rules.PiecesGone,
        ReceiptId.BossHeartContainer when source.SpriteType == SpriteId.HeartContainer => !Rules.LeavesHeart(Bosses.KeyOf(source.Dungeon?.Id)),
        ReceiptId.BossHeartContainer or ReceiptId.HeartContainer or ReceiptId.HeartContainerNoAnimation => Rules.ThreeHearts,
        _ => false,
    };

    // ---- healing ----------------------------------------------------------------------------------------------------
    private void Healing(HealthChangingArgs e)
    {
        if (!e.IsHealing)
            return;
        int kept = Rules.NoHealing ? e.NewHearts                                        // a new heart brings its own, full
            : e.NewHearts > 0 ? e.Change
            : e.IsByMod && (Rules.HeartsGone || Rules.PotionsGone || Rules.FairiesGone) ? 0   // what is refused is not had from another mod either
            : e.FillsAll ? Rules.FairiesGone && IsFountain ? 0 : e.Change
            : e.Change == OfHeart && Rules.HeartsGone ? 0
            : e.Change == OfFairy && Rules.FairiesGone ? 0
            : e.Change;
        if (kept >= e.Change)
            return;
        e.Change = kept;
        _tell |= e.IsWaitedFor;
    }

    private static bool IsFountain => Game.World.IsIndoors && (Game.Actors.OfType(SpriteId.FairyPond).Any() || Game.Actors.OfType(SpriteId.BigFairy).Any());

    // A potion is refused before it is drunk: it stays in its bottle.
    private void Using(ItemUsingArgs e)
    {
        if (!Rules.PotionsGone || e.Item != ItemId.Bottle || Game.Memory.link_item_bottle_index is not (>= 1 and <= 4 and var which))
            return;
        var drunk = Game.Items.Bottles[which - 1].Content;
        if (!IsPotion(drunk))
            return;
        if (drunk == BottleContent.GreenPotion && !Rules.NoPotions)
            return;   // (magic only: it heals nobody)
        e.Cancel = true;
        Game.Sound.PlayEffect(SoundEffect.Error);
        Notice.Say("No potions in this trial", "It stays in its bottle.", "potion");
    }

    public static bool IsPotion(BottleContent c) => c is BottleContent.RedPotion or BottleContent.GreenPotion or BottleContent.BluePotion;

    /// <summary>Another game file, or another moment of it.</summary>
    public void TakenUp() => _tell = false;

    public void Frame()
    {
        if (!Game.World.IsPlaying || Game.Actors.OfType(SpriteId.BigFairy).Any())
            return;
        if (_tell)
            Notice.Say("No healing in this trial", "Link goes on with the hearts he had.", "healing");
        _tell = false;
    }
}
