using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Presentation.Ui;

namespace HerosTrial;

/// <summary>How the bingo card stays on the screen while the game goes on.</summary>
internal enum CardSize { Hidden, Squares, Words }

/// <summary>
/// The bingo card while you play: a small one that stays in a corner, and a button that shows the whole quest at once. Both are
/// the player's choice, and there is neither until they make it.
/// </summary>
internal sealed class BingoCard
{
    public const string Setting = "Card";
    private readonly Trial _trial;
    private readonly ModSettings _settings;

    public BingoCard(Trial trial, ModContext ctx)
    {
        (_trial, _settings) = (trial, ctx.Settings);
        Game.Ui.Hud.Add("HerosTrial.Card", "Bingo card", p => { if (!Game.Players.HaveViews) Draw(p); });
        var open = ctx.AddControl("card", "Show the quest", "Your bingo card or your goals, seen whole at once. The game waits, and goes on when you close it.", (ControlInput)null, null);
        open.Pressed.Subscribe(() =>
        {
            if (_trial.Playing is { Quest: not null } run && Trial.InPlay && Game.World.IsPlaying)
                Game.Ui.Screens.Open(new QuestScreen(run));
        });
    }

    public static CardSize Of(ModSettings settings) => settings.Get(Setting, CardSize.Hidden);

    private void Draw(UiPainter p)
    {
        if (Of(_settings) is var size && size == CardSize.Hidden || _trial.Playing is not { Quest: { Kind: QuestKind.Bingo } quest } || !Trial.InPlay)
            return;
        if (Game.World.Module == GameModule.Interface && Game.Memory.submodule_index != 2)
            return;   // (the item menu has the card already, and the maps are seen whole)
        var (w, h) = SizeOf(p, size);
        float edge = 8 * p.S;
        Draw(p, new((int)(p.GameView.Right - edge - w), (int)(p.GameView.Bottom - edge - h), (int)w, (int)h), quest, size);
    }

    private static (float W, float H) SizeOf(UiPainter p, CardSize size) => size == CardSize.Squares ? (112 * p.S, 112 * p.S)
        : (Math.Min(490 * p.S, p.GameView.Width * 0.5f), Math.Min(404 * p.S, p.GameView.Height * 0.57f));

    private static void Draw(UiPainter p, Rectangle area, Quest quest, CardSize size)
    {
        if (size == CardSize.Words) QuestDrawing.Card(p, area, quest, small: true);
        else Squares(p, area, i => quest.Goals[i].Reached, quest.Made.SelectMany(l => l).ToHashSet());
    }

    /// <summary>The player's choice, its picture on top: where the card is, and how much of the screen it takes.</summary>
    public static ModMenu Page(ModSettings settings) => new ModMenu("Bingo card", "Hero's Trial")
        .RemadeWhen(() => Of(settings), () => Page(settings))
        .Image(Preview(Of(settings)), 0, 190)
        .Choice("On the screen", new[]
            {
                (CardSize.Hidden, "Not shown", "The card is a page of the item menu, with L and R."),
                (CardSize.Squares, "Small: squares", "Twenty-five little squares in the corner: dark to do, green done, gold once the line is made."),
                (CardSize.Words, "Large: the goals' names", "You read the goals as you play. It hides a good part of the picture: made for a wide screen."),
            }, () => Of(settings), v => settings.Set(Setting, v), "The bingo card stays on the screen while you play. Options, Video, Move the HUD puts it somewhere else.")
        .Text("To see the whole card at once instead, give a button to \"Show the quest\": Options, Controls, Change buttons.");

    // A little screen with the card in its corner: a field, Link, a few goals done and a line made.
    private static ModImage Preview(CardSize size)
    {
        const int W = 160, H = 90;
        var px = new uint[W * H];
        void Fill(int x, int y, int w, int h, uint c) { for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) px[j * W + i] = c; }
        static uint C(Color c) => c.PackedValue | 0xff000000;
        Fill(0, 0, W, H, C(new(58, 110, 52)));
        for (int i = 0; i < 46; i++) Fill(i * 37 % (W - 3), i * 53 % (H - 2), 3, 2, C(new(74, 132, 62)));
        Fill(W / 2 - 3, H / 2 - 4, 6, 8, C(new(40, 168, 72)));
        if (size != CardSize.Hidden)
        {
            bool words = size == CardSize.Words;
            int cw = words ? 15 : 4, ch = words ? 7 : 4, x0 = W - 4 - 5 * (cw + 1), y0 = H - 4 - 5 * (ch + 1);
            Fill(x0 - 2, y0 - 2, 5 * (cw + 1) + 3, 5 * (ch + 1) + 3, C(new(16, 18, 30)));
            for (int i = 0; i < 25; i++)
            {
                bool line = i / 5 == 1, done = line || i is 3 or 12 or 21;
                int x = x0 + i % 5 * (cw + 1), y = y0 + i / 5 * (ch + 1);
                Fill(x, y, cw, ch, C(line ? UiTheme.Gold : done ? UiTheme.Ok : new Color(58, 62, 88)));
                if (words) Fill(x + 2, y + 3, cw - 4 - i % 3 * 2, 1, C(done ? new(20, 24, 20) : new(208, 210, 224)));
            }
        }
        return new ModImage(W, H, px);
    }

    /// <summary>One square a goal: dark to do, green done, gold in a line that is made.</summary>
    public static void Squares(UiPainter p, Rectangle area, Func<int, bool> done, ICollection<int> inLine)
    {
        float pad = 5 * p.S, gap = 3 * p.S, side = (Math.Min(area.Width, area.Height) - 2 * pad - gap * (Quest.Side - 1)) / Quest.Side;
        p.Round(area, Color.Black * 0.6f, 6 * p.S);
        for (int i = 0; i < Quest.Side * Quest.Side; i++)
        {
            var cell = new Rectangle((int)(area.X + pad + i % Quest.Side * (side + gap)), (int)(area.Y + pad + i / Quest.Side * (side + gap)), (int)side, (int)side);
            p.Fill(cell, inLine.Contains(i) ? UiTheme.Gold : done(i) ? UiTheme.Ok : UiTheme.BarBack);
            p.Frame(cell, done(i) ? UiTheme.Top : UiTheme.Dim * 0.7f, Math.Max(1, (int)p.S));
        }
    }
}
