using Domain.Entities;
using Domain.helpers;
using Domain.ValueObjects;

namespace Application;

public record BotButton(string Text, string? CallbackData = null, string? Url = null)
{
    public static BotButton Cb(string text, string data) => new(text, CallbackData: data);
    public static BotButton Link(string text, string url) => new(text, Url: url);
}

public record BotKeyboard(IReadOnlyList<IReadOnlyList<BotButton>> Rows)
{
    public static BotKeyboard Of(params IReadOnlyList<BotButton>?[] rows) =>
        new(rows.Where(r => r is { Count: > 0 }).Cast<IReadOnlyList<BotButton>>().ToList());
}

public record IncomingMessage(
    long ChatId,
    long UserId,
    int MessageId,
    string? Text,
    string? PhotoFileId,
    bool HasPhoto);

public record IncomingCallback(
    string CallbackId,
    long ChatId,
    long UserId,
    int MessageId,
    bool MessageHasPhoto,
    string Data);

public record IncomingUpdate(IncomingMessage? Message, IncomingCallback? Callback);

public interface IBotPort
{
    Task SendTextAsync(long chatId, string html, BotKeyboard? kb = null, CancellationToken ct = default);

    Task SendPhotoAsync(long chatId, string fileId, string captionHtml, BotKeyboard? kb = null,
        CancellationToken ct = default);

    Task EditTextAsync(long chatId, int messageId, string html, BotKeyboard? kb = null, CancellationToken ct = default);
    Task EditMarkupAsync(long chatId, int messageId, BotKeyboard? kb = null, CancellationToken ct = default);
    Task SafeDeleteAsync(long chatId, int messageId, CancellationToken ct = default);

    Task AnswerCallbackAsync(string callbackId, string? text = null, bool alert = false,
        CancellationToken ct = default);

    Task EditPhotoAsync(long chatId, int messageId, string fileId, string captionHtml, BotKeyboard? kb = null,
        CancellationToken ct = default);
}

public enum WizardStepKey
{
    Title,
    Category,
    Date,
    Photo,
    Description,
    People,
    Group
}

public sealed class WizardDraft
{
    private WizardDraft() { }

    public long? EditEventId { get; private set; }
    public WizardStepKey Step { get; private set; }

    private EventTitle? _title;
    private Category? _category;
    private EventDate? _eventDate;
    private string? _photoFileId;
    private EventDescription? _description;
    private PeopleCount? _people;
    private GroupLink? _groupLink;

    public static WizardDraft ForCreate(WizardStepKey firstStep) =>
        new() { Step = firstStep };

    public static WizardDraft ForEdit(long eventId, WizardStepKey step) =>
        new() { EditEventId = eventId, Step = step };

    public void MoveTo(WizardStepKey nextStep)
    {
        if (EditEventId.HasValue)
            throw new InvalidOperationException("В режиме редактирования нельзя переходить на следующий шаг.");
        Step = nextStep;
    }

    public void SetTitle(EventTitle title) => _title = title ?? throw new ArgumentNullException(nameof(title));
    public void SetCategory(Category category) => _category = category ?? throw new ArgumentNullException(nameof(category));
    public void SetDate(EventDate? date) => _eventDate = date;
    public void SetPhoto(string? photoFileId) => _photoFileId = photoFileId;
    public void SetDescription(EventDescription description) => _description = description ?? throw new ArgumentNullException(nameof(description));
    public void SetPeople(PeopleCount people) => _people = people ?? throw new ArgumentNullException(nameof(people));
    public void SetGroupLink(GroupLink? link) => _groupLink = link; // или non-null, см. ниже

    public Result<Event> BuildEvent(long ownerId)
    {
        if (_title is null ||
            _description is null ||
            _category is null ||
            _people is null ||
            _groupLink is null) // убрать проверку, если GroupLink станет nullable
        {
            throw new InvalidOperationException("Черновик мероприятия заполнен не полностью.");
        }

        return Event.Create(
            ownerId,
            _title,
            _description,
            _category,
            _people,
            _eventDate,
            _groupLink,
            _photoFileId
        );
    }
}

public class UserSession
{
    private readonly List<string> _chosenCategories = [];
    private List<long>? _feedIds;
    private int _feedIndex;
    private long? _lastDislikedEventId;
    private int? _lastDislikedIndex;

    public WizardDraft? Wizard { get; private set; }
    public IReadOnlyList<string> ChosenCategories => _chosenCategories;
    public bool IsFeedExpired => _feedIds is null;
    public bool CanUndo => _lastDislikedEventId.HasValue;

    public void StartWizard(WizardDraft draft) => Wizard = draft;
    public void ClearWizard() => Wizard = null;

    public void ToggleCategory(string name)
    {
        if (!_chosenCategories.Remove(name))
            _chosenCategories.Add(name);
    }

    public void StartFeed(IEnumerable<long> ids)
    {
        _feedIds = ids.ToList();
        _feedIndex = 0;
        _lastDislikedEventId = null;
        _lastDislikedIndex = null;
    }

    public long? CurrentFeedId() =>
        _feedIds is not null && _feedIndex >= 0 && _feedIndex < _feedIds.Count
            ? _feedIds[_feedIndex]
            : null;

    public void Advance()
    {
        if (_feedIds is not null && _feedIndex < _feedIds.Count)
            _feedIndex++;
    }

    public void RecordLike()
    {
        _lastDislikedEventId = null;
        _lastDislikedIndex = null;
    }

    public void RecordDislike(long eventId)
    {
        _lastDislikedEventId = eventId;
        _lastDislikedIndex = _feedIndex;
    }

    public bool TryUndoDislike(out long eventId)
    {
        if (!_lastDislikedEventId.HasValue || !_lastDislikedIndex.HasValue || _feedIds is null)
        {
            eventId = 0;
            return false;
        }

        eventId = _lastDislikedEventId.Value;
        _feedIndex = _lastDislikedIndex.Value;
        _lastDislikedEventId = null;
        _lastDislikedIndex = null;
        return true;
    }

    public void ClearAll()
    {
        Wizard = null;
        _chosenCategories.Clear();
        _feedIds = null;
        _feedIndex = 0;
        _lastDislikedEventId = null;
        _lastDislikedIndex = null;
    }
}

public interface IStateStore
{
    UserSession GetOrCreate(long userId);
    void ClearAll(long userId);
}

public interface IDatabaseInitializer
{
    Task InitializeAsync(CancellationToken ct = default);
}