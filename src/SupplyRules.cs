using Triforge.Api;

namespace HerosTrial;

/// <summary>
/// What Link finds and carries: no hearts nor fairies dropped, smaller bags, half of the bombs, arrows and magic, empty
/// shelves. And what is counted: the rupees, the items used, the bottles emptied.
/// </summary>
internal sealed class SupplyRules
{
    private const int Bombs = 5, Arrows = 10;
    private const byte Heart = (byte)SpriteId.Heart, Rupee = (byte)SpriteId.GreenRupee;

    private readonly Trial _trial;
    private readonly Func<byte, byte> _prizes, _hidden;
    private readonly Func<ShopPlace, ShopWare> _wares;
    private Func<byte, byte> _othersPrizes, _othersHidden;   // another mod's (a randomizer's), asked first
    private Func<ShopPlace, ShopWare> _othersWares;
    private bool _set;
    private readonly BottleContent[] _bottles = new BottleContent[4];

    public SupplyRules(Trial trial)
    {
        _trial = trial;
        _prizes = p => Instead(_othersPrizes?.Invoke(p) ?? p);
        _hidden = p => Instead(_othersHidden?.Invoke(p) ?? p);
        _wares = at => _othersWares?.Invoke(at) ?? (Rules.EmptyShops && at.Ware != ShopWareKind.WitchRedPotion ? ShopWare.Nothing : null);
        Game.Events.Player.RupeesChanged.Subscribe(e =>
        {
            if (!_trial.Counts)
                return;
            if (e.Current > e.Previous) _trial.Playing.RupeesFound += e.Current - e.Previous;
            else _trial.Playing.RupeesSpent += e.Previous - e.Current;
        });
        Game.Events.Player.ItemUsing.Subscribe(e => { if (!e.Cancel && _trial.Counts) _trial.Playing.Items++; }, HandlerOrder.Last);
    }

    private Challenges Rules => _trial.Rules;

    private byte Instead(byte prize)
    {
        var rules = Rules;
        bool gone = (SpriteId)prize switch
        {
            SpriteId.Heart => rules.HeartsGone,
            SpriteId.Fairy => rules.FairiesGone,
            SpriteId.Bomb1 or SpriteId.Bombs4 or SpriteId.Bombs8 => rules.FewBombs && Game.Random.Chance(50),
            SpriteId.Arrows5 or SpriteId.Arrows10 => rules.FewArrows && Game.Random.Chance(50),
            SpriteId.SmallMagic or SpriteId.FullMagic => rules.LittleMagic && Game.Random.Chance(50),
            _ => false,
        };
        return gone ? Rupee : prize;
    }

    /// <summary>The rules are those of another game now: set, or the game's (another mod's) again.</summary>
    public void Apply()
    {
        var (rules, now) = (Rules, Game.Items.Functions);
        if (rules.Any)
        {
            _set = true;
            Keep();
        }
        else if (_set)
        {
            _set = false;
            if (now.Prizes == _prizes) now.Prizes = _othersPrizes;
            if (now.HiddenPrizes == _hidden) now.HiddenPrizes = _othersHidden;
            if (Game.Shops.Wares == _wares) Game.Shops.Wares = _othersWares;
            now.BombCapacity = now.ArrowCapacity = null;
            (now.PotionHealth, now.PotionMagic) = (0xa0, 0x80);
        }
    }

    // Again and again: a randomizer puts the items back as its seed has them once the seed is chosen, after these.
    private void Keep()
    {
        var (rules, now) = (Rules, Game.Items.Functions);
        if (now.Prizes != _prizes) (_othersPrizes, now.Prizes) = (now.Prizes, _prizes);
        if (now.HiddenPrizes != _hidden) (_othersHidden, now.HiddenPrizes) = (now.HiddenPrizes, _hidden);
        if (Game.Shops.Wares != _wares) (_othersWares, Game.Shops.Wares) = (Game.Shops.Wares, _wares);
        if (rules.FewBombs)
        {
            now.BombCapacity = Bombs;
            Game.Link.Bombs = Math.Min(Game.Link.Bombs, Bombs);   // (begun with more, by another mod: the game only stops at the very number)
        }
        if (rules.FewArrows)
        {
            now.ArrowCapacity = Arrows;
            Game.Link.Arrows = Math.Min(Game.Link.Arrows, Arrows);
        }
        // (drunk all the same, by a mod's own menu: it does nothing)
        if (rules.PotionsGone) now.PotionHealth = 0;
        if (rules.NoPotions) now.PotionMagic = 0;
        else if (rules.LittleMagic) now.PotionMagic = 0x40;
    }

    /// <summary>Another game file, or another moment of it.</summary>
    public void TakenUp() => Array.Clear(_bottles);

    public void Frame()
    {
        if (_set && Game.World.FrameCounter % 32 == 0)
            Keep();
        if (!Trial.InPlay)
            return;
        for (int i = 0; i < 4; i++)
        {
            var now = Game.Items.Bottles[i].Content;
            if (_trial.Counts && now == BottleContent.Empty)
            {
                if (HeartRules.IsPotion(_bottles[i])) _trial.Playing.Potions++;
                if (_bottles[i] == BottleContent.Fairy) _trial.Playing.Fairies++;
            }
            _bottles[i] = now;
        }
    }
}
