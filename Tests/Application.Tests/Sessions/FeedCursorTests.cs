using Application.Sessions;

namespace Application.Tests.Sessions;

[TestFixture]
public sealed class FeedCursorTests
{
    [Test]
    public void Constructor_WithNullIds_ThrowsArgumentNullException()
    {
        Assert.That(() => new FeedCursor(null!), Throws.ArgumentNullException);
    }

    [Test]
    public void Constructor_WithEmptyIds_HasNullCurrentIdAndCannotUndo()
    {
        var cursor = new FeedCursor([]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(cursor.CurrentId, Is.Null);
            Assert.That(cursor.CanUndo, Is.False);
            Assert.That(cursor.PeekUndoEventId(), Is.Null);
        }
    }

    [Test]
    public void Constructor_SnapshotsSourceSequence()
    {
        var source = new List<long> { 10, 20 };
        var cursor = new FeedCursor(source);

        source.Clear();
        source.Add(99);

        Assert.That(cursor.CurrentId, Is.EqualTo(10));
        cursor.MoveNext();
        Assert.That(cursor.CurrentId, Is.EqualTo(20));
    }

    [Test]
    public void RecordLike_AdvancesCursorAndClearsUndoState()
    {
        var cursor = new FeedCursor([10, 20, 30]);

        cursor.RecordDislike();
        Assert.That(cursor.CanUndo, Is.True);

        cursor.RecordLike();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(cursor.CurrentId, Is.EqualTo(30));
            Assert.That(cursor.CanUndo, Is.False);
            Assert.That(cursor.PeekUndoEventId(), Is.Null);
        }
    }

    [Test]
    public void RecordLike_WhenExhausted_DoesNothingAndPreservesCanUndo()
    {
        var cursor = new FeedCursor([10]);
        cursor.RecordDislike();

        cursor.RecordLike();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(cursor.CurrentId, Is.Null);
            Assert.That(cursor.CanUndo, Is.True);
            Assert.That(cursor.PeekUndoEventId(), Is.EqualTo(10));
        }
    }

    [Test]
    public void RecordDislike_AdvancesCursorAndEnablesUndo()
    {
        var cursor = new FeedCursor([10, 20]);

        cursor.RecordDislike();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(cursor.CurrentId, Is.EqualTo(20));
            Assert.That(cursor.CanUndo, Is.True);
            Assert.That(cursor.PeekUndoEventId(), Is.EqualTo(10));
        }
    }

    [Test]
    public void RecordDislike_TwiceInARow_OnlyRetainsLatestDislikedItem()
    {
        var cursor = new FeedCursor([10, 20, 30]);

        cursor.RecordDislike();
        cursor.RecordDislike();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(cursor.CurrentId, Is.EqualTo(30));
            Assert.That(cursor.PeekUndoEventId(), Is.EqualTo(20));
        }

        cursor.CommitUndo();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(cursor.CurrentId, Is.EqualTo(20));
            Assert.That(cursor.CanUndo, Is.False);
        }
    }

    [Test]
    public void RecordDislike_OnLastItem_ExhaustsFeedButAllowsUndo()
    {
        var cursor = new FeedCursor([10]);

        cursor.RecordDislike();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(cursor.CurrentId, Is.Null);
            Assert.That(cursor.CanUndo, Is.True);
            Assert.That(cursor.PeekUndoEventId(), Is.EqualTo(10));
        }

        cursor.CommitUndo();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(cursor.CurrentId, Is.EqualTo(10));
            Assert.That(cursor.CanUndo, Is.False);
        }
    }

    [Test]
    public void RecordDislike_WhenAlreadyExhausted_DoesNotOverwriteLastDisliked()
    {
        var cursor = new FeedCursor([10]);
        cursor.RecordDislike();

        cursor.RecordDislike();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(cursor.CurrentId, Is.Null);
            Assert.That(cursor.CanUndo, Is.True);
            Assert.That(cursor.PeekUndoEventId(), Is.EqualTo(10));
        }
    }

    [Test]
    public void MoveNext_AdvancesCursorAndClearsUndoState()
    {
        var cursor = new FeedCursor([10, 20, 30]);
        cursor.RecordDislike();

        cursor.MoveNext();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(cursor.CurrentId, Is.EqualTo(30));
            Assert.That(cursor.CanUndo, Is.False);
            Assert.That(cursor.PeekUndoEventId(), Is.Null);
        }
    }

    [Test]
    public void MoveNext_WhenExhausted_DoesNothingAndPreservesCanUndo()
    {
        var cursor = new FeedCursor([10]);
        cursor.RecordDislike();

        cursor.MoveNext();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(cursor.CurrentId, Is.Null);
            Assert.That(cursor.CanUndo, Is.True);
            Assert.That(cursor.PeekUndoEventId(), Is.EqualTo(10));
        }
    }

    [Test]
    public void SkipMissing_AdvancesWithoutClearingUndoState()
    {
        var cursor = new FeedCursor([10, 20, 30]);
        cursor.RecordDislike();

        cursor.SkipMissing();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(cursor.CurrentId, Is.EqualTo(30));
            Assert.That(cursor.CanUndo, Is.True);
            Assert.That(cursor.PeekUndoEventId(), Is.EqualTo(10));
        }
    }

    [Test]
    public void SkipMissing_WhenExhausted_IsNoOp()
    {
        var cursor = new FeedCursor([10]);
        cursor.SkipMissing();

        cursor.SkipMissing();

        Assert.That(cursor.CurrentId, Is.Null);
    }

    [Test]
    public void PeekUndoEventId_DoesNotMutateCursorState()
    {
        var cursor = new FeedCursor([10, 20]);
        cursor.RecordDislike();

        var first = cursor.PeekUndoEventId();
        var second = cursor.PeekUndoEventId();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first, Is.EqualTo(10));
            Assert.That(second, Is.EqualTo(10));
            Assert.That(cursor.CurrentId, Is.EqualTo(20));
            Assert.That(cursor.CanUndo, Is.True);
        }
    }

    [Test]
    public void CommitUndo_WhenCannotUndo_DoesNotChangePosition()
    {
        var cursor = new FeedCursor([10, 20, 30]);
        cursor.RecordLike();

        cursor.CommitUndo();

        Assert.That(cursor.CurrentId, Is.EqualTo(20));
    }

    [Test]
    public void CommitUndo_AfterSkipMissing_ReturnsToOriginalDislikedIndex()
    {
        var cursor = new FeedCursor([10, 20, 30, 40]);
        cursor.RecordDislike(); // disliked 10 (index 0), now at 20 (index 1)
        cursor.SkipMissing();   // skipped 20, now at 30 (index 2)
        cursor.SkipMissing();   // skipped 30, now at 40 (index 3)

        cursor.CommitUndo();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(cursor.CurrentId, Is.EqualTo(10));
            Assert.That(cursor.CanUndo, Is.False);
            Assert.That(cursor.PeekUndoEventId(), Is.Null);
        }
    }

    [Test]
    public void CommitUndo_CalledTwice_SecondCallIsNoOp()
    {
        var cursor = new FeedCursor([10, 20]);
        cursor.RecordDislike();

        cursor.CommitUndo();
        cursor.MoveNext();
        cursor.CommitUndo();

        Assert.That(cursor.CurrentId, Is.EqualTo(20));
    }
}
