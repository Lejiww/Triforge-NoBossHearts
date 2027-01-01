using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Triforge.Api;
using Triforge.Presentation.Ui;

namespace HerosTrial;

/// <summary>
/// A friend's code, written on a grid of letters. Controller: the arrows move, A adds the letter, X erases the last one, Y pastes what was
/// copied elsewhere, B leaves. A keyboard types straight in. What the code says is shown as soon as it is whole, the cursor then on "OK".
/// </summary>
internal sealed class CodeScreen : ModHdScreen
{
    private const int Columns = 8;
    private const string Paste = "Paste", Erase = "Erase", Done = "OK";
    private static readonly string[] s_keys = Codes.Letters.Select(c => c.ToString()).Concat(new[] { Paste, Erase, Done }).ToArray();

    private readonly Action<Challenges, int> _done;
    private string _code = "", _said;
    private int _cursor;
    private (Challenges Trial, int Draw)? _read;
    private KeyboardState? _before;   // (none yet: a key already held when the screen opens is not pressed on it)
    private double _erasesAt;
    private readonly List<(Rectangle Rect, int Key)> _rects = new();

    public CodeScreen(Action<Challenges, int> done) => _done = done;

    public override bool TakesKeyboard => true;
    public override bool KeepsSound => true;

    public override void Update(UiInput input)
    {
        // (a letter typed is only a letter: its key may be the controller's A or B too)
        if (Typing(input))
            return;
        int before = _cursor, row = _cursor / Columns, last = Codes.Letters.Length;
        if (input.Left) _cursor = (_cursor + s_keys.Length - 1) % s_keys.Length;
        if (input.Right) _cursor = (_cursor + 1) % s_keys.Length;
        // (the last row has three wide keys under the eight letters)
        int Wide(int column) => last + Math.Min(2, column * 3 / Columns);
        int Above(int wide) => (wide - last) * Columns / 3 + 1;
        if (input.Up) _cursor = _cursor >= last ? last - Columns + Above(_cursor) : row == 0 ? Wide(_cursor) : _cursor - Columns;
        if (input.Down) _cursor = _cursor >= last ? Above(_cursor) : _cursor + Columns < last ? _cursor + Columns : Wide(_cursor % Columns);
        if (_cursor != before) Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        if (input.Confirm) Press(_cursor);
        else if (input.PageDown) Press(Array.IndexOf(s_keys, Erase));
        else if (input.PageUp) Press(Array.IndexOf(s_keys, Paste));
        else if (input.Back) Leave();
        else if (input.Click)
            foreach (var (rect, key) in _rects)
                if (rect.Contains(input.Mouse))
                {
                    Press(_cursor = key);
                    break;
                }
    }

    // The keyboard: its letters, Backspace, Escape, Ctrl+V. True: what was done was for it alone.
    private bool Typing(UiInput input)
    {
        var (now, before) = (input.Keyboard, _before ?? input.Keyboard);
        _before = now;
        bool Pressed(Keys key) => now.IsKeyDown(key) && !before.IsKeyDown(key);
        if ((now.IsKeyDown(Keys.LeftControl) || now.IsKeyDown(Keys.RightControl)) && now.IsKeyDown(Keys.V))
        {
            if (Pressed(Keys.V)) Pasted();
            return true;
        }
        if (Pressed(Keys.Escape))
        {
            Leave();
            return true;
        }
        if (now.IsKeyDown(Keys.Back))
        {
            bool first = Pressed(Keys.Back);
            if (first || Age >= _erasesAt)   // (held, it goes on)
            {
                if (_code.Length > 0) Erased();
                _erasesAt = Age + (first ? 0.4 : 0.06);
            }
            return true;
        }
        string typed = Codes.Clean(input.Text);
        if (typed.Length > 0)
            Add(typed);
        return typed.Length > 0 || now.GetPressedKeys().Any(k => k is >= Keys.A and <= Keys.Z or >= Keys.D0 and <= Keys.D9 or >= Keys.NumPad0 and <= Keys.NumPad9 or Keys.Space or Keys.OemMinus);
    }

    private void Press(int key)
    {
        switch (s_keys[key])
        {
            case Erase: Erased(); break;
            case Paste: Pasted(); break;
            case Done when _read is { } read:
                Game.Sound.PlayEffect(SoundEffect.SwordShine);
                _done(read.Trial, read.Draw);
                Close();
                break;
            case Done:
                Game.Sound.PlayEffect(SoundEffect.Error);
                _said = "The code is not whole yet: it has 8 letters, or 20.";
                break;
            default: Add(s_keys[key]); break;
        }
    }

    private void Add(string letters)
    {
        if (_code.Length >= Codes.Long)
        {
            Game.Sound.PlayEffect(SoundEffect.Error);
            return;
        }
        Changed((_code + letters)[..Math.Min(Codes.Long, _code.Length + letters.Length)]);
        Game.Sound.PlayEffect(SoundEffect.MenuCursor);
    }

    private void Erased()
    {
        Game.Sound.PlayEffect(_code.Length > 0 ? SoundEffect.MenuCursor : SoundEffect.Error);
        if (_code.Length > 0)
            Changed(_code[..^1]);
    }

    private void Pasted()
    {
        string found = Codes.Find(Game.Ui.ClipboardText);
        if (found.Length == 0)
        {
            Game.Sound.PlayEffect(SoundEffect.Error);
            _said = "There is no code to paste: copy one first.";
            return;
        }
        Changed(found[..Math.Min(found.Length, Codes.Long)]);
        Game.Sound.PlayEffect(SoundEffect.MenuCursor);
    }

    private void Changed(string code)
    {
        (_code, _said, _read) = (code, null, null);
        if (Codes.Read(code, out var trial, out int draw))
            (_read, _cursor) = ((trial, draw), s_keys.Length - 1);
        else if (code.Length == Codes.Long)
            _said = "This code cannot be read. Check each letter, and that you and your friend have the same version of Hero's Trial.";
        else if (code.Length == Codes.Short)
            _said = "A short code ends here, and this one cannot be read: check its letters. A long one goes on, up to 20.";
    }

    private void Leave()
    {
        Game.Sound.PlayEffect(SoundEffect.MenuClose);
        Close();
    }

    public override void Draw(UiPainter p)
    {
        p.Background();
        float S = p.S, W = Math.Min(p.Width - 80 * S, 900 * S), x = (p.Width - W) / 2, y = 24 * S, gap = 8 * S;
        p.TextCentered("Enter a friend's code", p.Width / 2f, y, UiTheme.Gold, UiTextSize.Title);
        y += p.LineHeight(UiTextSize.Title) + 2 * S;
        p.TextCentered(p.Ellipsis("The same challenges for you, and the same goals", W, UiTextSize.Normal), p.Width / 2f, y, UiTheme.Text);
        y += p.LineHeight(UiTextSize.Normal) + 14 * S;

        // ---- what is written
        var field = new Rectangle((int)x, (int)y, (int)W, (int)(p.LineHeight(UiTextSize.Large) + 22 * S));
        p.Fill(field, Color.Black * 0.5f);
        p.Frame(field, _read != null ? UiTheme.Ok : UiTheme.Gold, Math.Max(1, (int)S));
        string shown = Codes.Shown(_code) + (_code.Length is > 0 and < Codes.Long && _code.Length % 4 == 0 && _read == null ? "-" : "");
        p.TextCentered(shown + (_read == null && (int)(Age * 2) % 2 == 0 ? "|" : ""), p.Width / 2f, field.Y + 11 * S, _read != null ? UiTheme.Ok : UiTheme.Text, UiTextSize.Large);
        y = field.Bottom + 12 * S;

        // ---- the letters, then what the code says under them
        float foot = p.Height - p.LineHeight(UiTextSize.Small) - 16 * S, says = p.LineHeight(UiTextSize.Normal) + 3 * p.LineHeight(UiTextSize.Small) + 20 * S;
        int rows = Codes.Letters.Length / Columns;
        float wide = (W - (Columns - 1) * gap) / Columns, high = Math.Min(58 * S, (foot - 12 * S - says - y - rows * gap) / (rows + 1));
        _rects.Clear();
        for (int k = 0; k < s_keys.Length; k++)
        {
            bool letter = k < Codes.Letters.Length;
            float w = letter ? wide : (W - 2 * gap) / 3;
            int column = letter ? k % Columns : k - Codes.Letters.Length, row = letter ? k / Columns : rows;
            var r = new Rectangle((int)(x + column * (w + gap)), (int)(y + row * (high + gap)), (int)w, (int)high);
            bool on = k == _cursor, off = s_keys[k] == Done && _read == null;
            p.Fill(r, on ? UiTheme.RowSel : UiTheme.Row);
            if (on) p.Ringed(r);
            var size = letter ? UiTextSize.Large : UiTextSize.Normal;
            p.TextCentered(s_keys[k], r.Center.X, r.Y + (r.Height - p.LineHeight(size)) / 2, off ? UiTheme.Faint : on ? UiTheme.Gold : UiTheme.Text, size);
            _rects.Add((r, k));
        }
        y += (rows + 1) * (high + gap) + 6 * S;
        if (_read is { } read)
        {
            p.TextCentered(Name(read.Trial, read.Draw), p.Width / 2f, y, UiTheme.Gold);
            y += p.LineHeight(UiTextSize.Normal) + 2 * S;
            foreach (var line in p.Wrap(string.Join(", ", read.Trial.On().Select(c => c.Name)), W, UiTextSize.Small, 3))
            {
                p.TextCentered(line, p.Width / 2f, y, UiTheme.Text, UiTextSize.Small);
                y += p.LineHeight(UiTextSize.Small);
            }
        }
        else
            foreach (var line in p.Wrap(_said ?? "It has 8 letters for a trial that is ready to play, 20 for your friend's own mix. Zero and O are the same here, and so are 1, I and L.", W, UiTextSize.Small, 3))
            {
                p.TextCentered(line, p.Width / 2f, y, _said != null ? UiTheme.Bad : UiTheme.Dim, UiTextSize.Small);
                y += p.LineHeight(UiTextSize.Small);
            }
        if (p.Touching)
            return;
        float at = x;
        void Key(string action, string what) => at += p.Glyph(action, at, foot) + 7 * S + p.Text(what, at + p.Glyph(action, at, foot, false) + 7 * S, foot, UiTheme.Dim, UiTextSize.Small) + 22 * S;
        Key("Cross", "Letter");
        Key("Confirm", s_keys[_cursor] switch { Done => "Take this trial", Erase => "Erase", Paste => "Paste", _ => "Add" });
        Key("PageDown", "Erase");
        Key("PageUp", "Paste");
        Key("Back", "Back");
    }

    /// <summary>"Bingo of 2027-01-01, level 4".</summary>
    private static string Name(Challenges trial, int draw) => $"{trial.Mode}{(trial.Quest != QuestKind.None && trial.OfTheDay ? $" ({Codes.DayOf(draw)})" : "")}, level {trial.Level}";
}
