namespace HerosTrial;

/// <summary>
/// What the game asks of one mod only (what a shop sells, what a prize is), shared with the others that answer it too: theirs is
/// asked first. Another mod may put its own answer over this one, which asks it in turn: that one is left where it is, or each would ask the other without end.
/// </summary>
internal sealed class Shared<TAsked, TGiven>
{
    private readonly Func<Func<TAsked, TGiven>> _now;
    private readonly Action<Func<TAsked, TGiven>> _put;
    private readonly Func<TAsked, TGiven> _mine;
    private readonly TAsked _try;
    private Func<TAsked, TGiven> _others, _over;   // the one asked first; the one that asks this one
    private bool _trying, _reached;

    /// <param name="answer">The answer, from what is asked and the other mod's function (null: none).</param>
    /// <param name="tryWith">Something to ask that changes nothing.</param>
    public Shared(Func<Func<TAsked, TGiven>> now, Action<Func<TAsked, TGiven>> put, Func<TAsked, Func<TAsked, TGiven>, TGiven> answer, TAsked tryWith)
    {
        (_now, _put, _try) = (now, put, tryWith);
        _mine = asked =>
        {
            if (!_trying)
                return answer(asked, _others);
            _reached = true;
            return default;
        };
    }

    /// <summary>This answer is asked from now on, whoever put another one since.</summary>
    public void Take()
    {
        var now = _now();
        if (now == _mine || now != null && now == _over)
            return;
        if (now != null && AsksThis(now))
        {
            _over = now;
            return;
        }
        (_others, _over) = (now, null);
        _put(_mine);
    }

    /// <summary>The others' again. One that asks this one is left there: with no rule, this one only passes on what it is asked.</summary>
    public void Leave()
    {
        if (_now() == _mine)
            _put(_others);
    }

    private bool AsksThis(Func<TAsked, TGiven> other)
    {
        (_trying, _reached) = (true, false);
        try { other(_try); }
        catch (Exception) { }   // (its own affair: it is asked again in play)
        finally { _trying = false; }
        return _reached;
    }
}
