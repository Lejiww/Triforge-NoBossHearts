using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Triforge.Api;

namespace HerosTrial;

/// <summary>A trial as it is written, with its seal: changed by hand in its file, it does not match any more, and its figures say so for good.</summary>
public sealed class SealedRun
{
    public string Run { get; set; }
    public string Seal { get; set; }

    private static readonly byte[] s_key = SHA256.HashData(Encoding.UTF8.GetBytes("Hero's Trial: what was played stands as it was played"));
    private static string SealOf(string text) => Convert.ToHexString(HMACSHA256.HashData(s_key, Encoding.UTF8.GetBytes(text)));

    public static SealedRun Of(Run run)
    {
        string text = JsonSerializer.Serialize(run);
        return new() { Run = text, Seal = SealOf(text) };
    }

    internal Run Open()
    {
        Run run = null;
        try { run = JsonSerializer.Deserialize<Run>(Run ?? "null"); }
        catch (JsonException) { }   // (what is left of it cannot be read: there is no trial any more)
        if (run != null && SealOf(Run) != Seal)
            run.Altered = true;
        return run;
    }
}

/// <summary>What a trial is played with: this Triforge, its game data, and each mod with the print of its code.</summary>
public sealed class PlayedWith
{
    public string Triforge { get; set; }
    public string Data { get; set; }
    public List<ModFingerprint> Mods { get; set; } = new();

    internal static PlayedWith Now() => new() { Triforge = Game.Version.ToString(3), Data = Game.Data.Fingerprint, Mods = Game.Mods.Fingerprints.ToList() };

    /// <summary>Eight letters for all of it: two players who have the same played the same game, with the same mods.</summary>
    internal string Print
    {
        get
        {
            var all = new StringBuilder(Triforge).Append('|').Append(Data);
            foreach (var m in Mods)
                all.Append('|').Append(m.Id).Append(' ').Append(m.Version).Append(' ').Append(m.Code);
            string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(all.ToString())));
            return $"{hash[..4]}-{hash[4..8]}";
        }
    }

    /// <summary>What is not as it was when the trial began, in words.</summary>
    internal IEnumerable<string> ChangedSince(PlayedWith began)
    {
        foreach (var m in Mods)
        {
            var then = began.Mods.Find(o => o.Id == m.Id);
            if (then == null)
                yield return $"Added: {m.Name} {m.Version}";
            else if (then.Version != m.Version)
                yield return $"Now {m.Version}: {m.Name}";
            else if (then.Code != m.Code)
                yield return $"Other code: {m.Name} {m.Version}";
        }
        foreach (var then in began.Mods.Where(o => Mods.All(m => m.Id != o.Id)))
            yield return $"Removed: {then.Name}";
        if (Triforge != began.Triforge)
            yield return $"Now {Triforge}: Triforge";
        if (Data != began.Data)
            yield return "Other game data";
    }
}
