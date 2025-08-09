using VocabToast.Core.Abstractions;
using VocabToast.Core.Models;

namespace VocabToast.Core.Services;
public class ReviewService
{
    private readonly IVocabSource _vocab;
    private readonly IStateStore _store;
    private Dictionary<string, ReviewProgress> _state;
    private readonly TimeSpan _defaultSnooze;

    public ReviewService(IVocabSource vocab, IStateStore store, TimeSpan? defaultSnooze = null)
    {
        _vocab = vocab;
        _store = store;
        _state = store.Load();
        _defaultSnooze = defaultSnooze ?? TimeSpan.FromMinutes(10);
    }

    public WordCard? GetNext()
    {
        var words = _vocab.GetAll();
        var now = DateTime.Now;

        // Simple policy: prefer not-read, then due (no snooze or snooze passed), then least seen.
        var scored = words
            .Select(w =>
            {
                var id = Key(w);
                _state.TryGetValue(id, out var p);
                bool isRead = p?.ReadAt != null;
                bool snoozed = p?.SnoozeUntil != null && p.SnoozeUntil > now;
                int seen = p?.Seen ?? 0;
                int priority = (isRead ? 2 : 0) + (snoozed ? 10 : 0); // 0 best, 12 worst
                return (w, priority, seen);
            })
            .OrderBy(t => t.priority).ThenBy(t => t.seen)
            .Select(t => t.w)
            .ToList();

        return scored.FirstOrDefault();
    }

    public void MarkRead(WordCard w)
    {
        var id = Key(w);
        var p = GetOrAdd(id);
        p.Seen++;
        p.LastSeenAt = DateTime.Now;
        p.ReadAt = DateTime.Now;
        p.SnoozeUntil = null;
        _store.Save(_state);
    }

    public void Snooze(WordCard w, TimeSpan? span = null)
    {
        var id = Key(w);
        var p = GetOrAdd(id);
        p.Seen++;
        p.LastSeenAt = DateTime.Now;
        p.SnoozeUntil = DateTime.Now + (span ?? _defaultSnooze);
        _store.Save(_state);
    }

    public void SeenOnly(WordCard w)
    {
        var id = Key(w);
        var p = GetOrAdd(id);
        p.Seen++;
        p.LastSeenAt = DateTime.Now;
        _store.Save(_state);
    }

    private ReviewProgress GetOrAdd(string id)
    {
        if (!_state.TryGetValue(id, out var p))
        {
            p = new ReviewProgress { WordId = id, Seen = 0 };
            _state[id] = p;
        }
        return p;
    }

    private static string Key(WordCard w) => (w.Id?.Trim().ToLowerInvariant()) switch
    {
        { Length: > 0 } s => s,
        _ => w.Word.Trim().ToLowerInvariant()
    };
}