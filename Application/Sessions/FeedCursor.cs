namespace Application.Sessions;

public sealed class FeedCursor
{
    private sealed record DislikedItem(long EventId, int Index);

    private readonly IReadOnlyList<long> _ids;
    private int _index;
    private DislikedItem? _lastDisliked;

    public FeedCursor(IEnumerable<long> ids)
    {
        ArgumentNullException.ThrowIfNull(ids);
        _ids = ids.ToList();
    }

    public long? CurrentId => _index < _ids.Count ? _ids[_index] : null;
    public bool CanUndo => _lastDisliked is not null;

    public void RecordLike()
    {
        if (CurrentId is null) return;
        _lastDisliked = null;
        _index++;
    }

    public void RecordDislike()
    {
        if (CurrentId is not { } id) return;
        _lastDisliked = new DislikedItem(id, _index);
        _index++;
    }

    public void MoveNext()
    {
        if (CurrentId is null) return;
        _lastDisliked = null;
        _index++;
    }

    public void SkipMissing()
    {
        if (_index < _ids.Count) _index++;
    }

    public long? PeekUndoEventId() => _lastDisliked?.EventId;

    public void CommitUndo()
    {
        if (_lastDisliked is null) return;
        _index = _lastDisliked.Index;
        _lastDisliked = null;
    }
}