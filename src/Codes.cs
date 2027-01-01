using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;

namespace HerosTrial;

/// <summary>
/// A trial in a few letters, to give to a friend: every challenge, and what its quest was drawn with, so that the goals are the same. A trial
/// ready made takes 8 letters, a mix of one's own 20. Numbers and letters only, without I, L, O and U, which are read as 1, 1, 0 and V.
/// The goals and the trials of this version are in its last letters too: one that has others does not take it for another trial.
/// </summary>
internal static class Codes
{
    public const int Short = 8, Long = 20, Most = 1 << 24;
    public const string Letters = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
    private const int CheckBits = 10;
    private static readonly DateTime s_first = new(2026, 1, 1);

    // ---- what a quest is drawn with: a number, or the day's
    /// <summary>A card that nobody had.</summary>
    public static int Chance() => Random.Shared.Next(Most);
    public static int Today => Test.Day is { } day ? NumberOf(DateTime.Parse(day, CultureInfo.InvariantCulture)) : NumberOf(DateTime.UtcNow);
    private static int NumberOf(DateTime day) => Math.Clamp((int)(day.Date - s_first).TotalDays, 0, 36500);
    public static string DayOf(int number) => s_first.AddDays(Math.Min(number, 36500)).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    // ---- the lines of the pages: what each can be, in an order that stays
    private static readonly int[] s_goals = { 1, 3, 5, 10 }, s_lines = { 1, 2, 3, 5, Quest.AllLines.Length }, s_quest = { 0, 30, 45, 60, 90, 120, 180 }, s_lives = { 0, 10, 5, 3, 1 },
        s_damage = { 1, 2, 4 }, s_toll = { 0, 10, 20, 50 }, s_game = { 0, 480, 360, 300, 240, 180, 120 }, s_dungeon = { 0, 30, 20, 15, 10 }, s_ebb = { 0, 5, 3, 1 }, s_curses = { 0, 10, 5, 3 };

    // Every line of a trial, written or read by the same list.
    private static void Lines(Challenges c, IBits b)
    {
        c.Quest = (QuestKind)b.Number((int)c.Quest, 2);
        c.Goals = b.One(c.Goals, s_goals, 2);
        c.Lines = b.One(c.Lines, s_lines, 3);
        c.QuestLength = b.Number(c.QuestLength, 2);
        c.Among = (GoalKind)b.Number((int)c.Among, 3);
        c.OfTheDay = b.Flag(c.OfTheDay);
        c.QuestLimit = b.One(c.QuestLimit, s_quest, 3);
        c.NoBossHearts = b.Flag(c.NoBossHearts);
        c.KeptHearts = Bosses.Keys.Where(k => b.Flag(c.KeptHearts.Contains(k))).ToList();
        c.NoPieces = b.Flag(c.NoPieces);
        c.ThreeHearts = b.Flag(c.ThreeHearts);
        c.OneHit = b.Flag(c.OneHit);
        c.NoPotions = b.Flag(c.NoPotions);
        c.NoFairies = b.Flag(c.NoFairies);
        c.NoHearts = b.Flag(c.NoHearts);
        c.NoHealing = b.Flag(c.NoHealing);
        c.Lives = b.One(c.Lives, s_lives, 3);
        c.Damage = b.One(c.Damage, s_damage, 2);
        c.ToughEnemies = b.Flag(c.ToughEnemies);
        c.BluntSword = b.Flag(c.BluntSword);
        c.NoShield = b.Flag(c.NoShield);
        c.NoMail = b.Flag(c.NoMail);
        c.PerfectBosses = b.Flag(c.PerfectBosses);
        c.DeadlyPits = b.Flag(c.DeadlyPits);
        c.FewBombs = b.Flag(c.FewBombs);
        c.FewArrows = b.Flag(c.FewArrows);
        c.LittleMagic = b.Flag(c.LittleMagic);
        c.EmptyShops = b.Flag(c.EmptyShops);
        c.Toll = b.One(c.Toll, s_toll, 2);
        c.GameLimit = b.One(c.GameLimit, s_game, 3);
        c.DungeonLimit = b.One(c.DungeonLimit, s_dungeon, 3);
        c.Ebb = b.One(c.Ebb, s_ebb, 2);
        c.Curses = b.One(c.Curses, s_curses, 2);
        c.Forever = (Curse)b.Number((int)c.Forever, 3);
    }

    /// <summary>"K7QX-4MPD"; null: the game as it always was, or a trial these pages cannot make.</summary>
    public static string Of(Challenges trial, int draw)
    {
        if (!trial.Any)
            return null;
        var c = trial.Copy().Tidy();
        var b = new Written();
        int mode = Array.FindIndex(Challenges.Modes, m => m.Set.Copy().Tidy().Same(c));
        b.Number(mode < 0 ? 1 : 0, 1);
        b.Number(c.Quest == QuestKind.None ? 0 : Math.Clamp(draw, 0, Most - 1), 24);
        if (mode >= 0)
            b.Number(mode, 5);
        else
            Lines(c, b);
        int length = mode >= 0 ? Short : Long;
        b.Fill(length * 5 - CheckBits);
        b.Number(Check(b.All), CheckBits);
        if (b.Wrong)
            return null;
        var all = b.All;
        var letters = new char[length];
        for (int i = length - 1; i >= 0; i--, all >>= 5)
            letters[i] = Letters[(int)(all & 31)];
        return Shown(new string(letters));
    }

    /// <summary>The trial of a code, and what its quest is drawn with; false: a letter is wrong, or it is another version's.</summary>
    public static bool Read(string code, out Challenges trial, out int draw)
    {
        (trial, draw) = (null, 0);
        string letters = Clean(code);
        if (letters.Length is not (Short or Long))
            return false;
        BigInteger all = 0;
        foreach (char letter in letters)
            all = all << 5 | Letters.IndexOf(letter);
        if ((int)(all & (1 << CheckBits) - 1) != Check(all >> CheckBits))
            return false;
        var b = new Reading(all, letters.Length * 5);
        bool own = b.Number(0, 1) == 1;
        draw = b.Number(0, 24);
        if (own != (letters.Length == Long))
            return false;
        if (own)
            Lines(trial = new Challenges(), b);
        else if (b.Number(0, 5) is var mode && mode < Challenges.Modes.Length)
            trial = Challenges.Modes[mode].Set.Copy();
        if (trial == null || b.Wrong || !trial.Tidy().Any)
            trial = null;
        return trial != null;
    }

    /// <summary>What was typed or pasted, as a code is written: its own letters only.</summary>
    public static string Clean(string typed) => new((typed ?? "").ToUpperInvariant().Select(c => c switch { 'I' or 'L' => '1', 'O' => '0', 'U' => 'V', _ => c }).Where(c => Letters.Contains(c)).ToArray());

    /// <summary>The code in a text that was copied, with words around it or not; "": there is none.</summary>
    public static string Find(string text)
    {
        foreach (Match m in Regex.Matches(text ?? "", @"(?<![A-Za-z0-9])[A-Za-z0-9]{4}(?:[- ]?[A-Za-z0-9]{4}){1,4}(?![A-Za-z0-9])"))
            if (Read(m.Value, out _, out _))
                return Clean(m.Value);
        // (one that cannot be read, alone: shown as it is, to be looked at again)
        string alone = (text ?? "").Trim();
        return alone.Length <= Long + 8 && Clean(alone) is { Length: Short or Long } letters ? letters : "";
    }

    /// <summary>In fours: "K7QX-4MPD".</summary>
    public static string Shown(string letters) => string.Join("-", letters.Chunk(4).Select(four => new string(four)));

    // ---- a wrong letter is seen, and another version's goals or trials too
    private static int Check(BigInteger all) => (int)(Lot.Of($"{all.ToString(CultureInfo.InvariantCulture)} {s_version.Value}") & (1 << CheckBits) - 1);
    private static readonly Lazy<string> s_version = new(() =>
    {
        var said = new StringBuilder();
        foreach (var g in Goals.All)
            said.Append($"{g.Id} {g.Kind} {g.Minutes} {g.Target}|");
        foreach (var (name, _, set) in Challenges.Modes)
            said.Append($"{name} {System.Text.Json.JsonSerializer.Serialize(set)}|");
        return Lot.Of(said.ToString()).ToString(CultureInfo.InvariantCulture);
    });

    // ---- numbers of a few bits, one after the other
    private interface IBits
    {
        int Number(int value, int bits);
        bool Flag(bool value) => Number(value ? 1 : 0, 1) == 1;
        int One(int value, int[] among, int bits);
    }

    private sealed class Written : IBits
    {
        public BigInteger All { get; private set; }
        public bool Wrong { get; private set; }
        private int _count;

        public int Number(int value, int bits)
        {
            Wrong |= value < 0 || value >= 1 << bits;
            (All, _count) = (All << bits | (value & (1 << bits) - 1), _count + bits);
            return value;
        }

        public int One(int value, int[] among, int bits)
        {
            Number(Array.IndexOf(among, value), bits);
            return value;
        }

        public void Fill(int count)
        {
            Wrong |= _count > count;
            while (_count < count)
                Number(0, 1);
        }
    }

    private sealed class Reading : IBits
    {
        private readonly BigInteger _all;
        private int _left;
        public bool Wrong { get; private set; }
        public Reading(BigInteger all, int count) => (_all, _left) = (all, count);

        public int Number(int value, int bits) => (int)(_all >> (_left -= bits) & (1 << bits) - 1);

        public int One(int value, int[] among, int bits)
        {
            int at = Number(0, bits);
            Wrong |= at >= among.Length;
            return among[Math.Min(at, among.Length - 1)];
        }
    }
}
