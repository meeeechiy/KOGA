using Domain.Entities;
using Domain.helpers;
using Domain.ValueObjects;

namespace Application.Wizard;

public sealed class WizardDraft
{
    private EventTitle? _title;
    private Category? _category;
    private EventDate? _eventDate;
    private string? _photoFileId;
    private EventDescription? _description;
    private PeopleCount? _people;
    private GroupLink? _groupLink;

    public void SetTitle(EventTitle title)
    {
        ArgumentNullException.ThrowIfNull(title);
        _title = title;
    }

    public void SetCategory(Category category)
    {
        ArgumentNullException.ThrowIfNull(category);
        _category = category;
    }

    public void SetDate(EventDate? date) => _eventDate = date;
    public void SetPhoto(string? photoFileId) => _photoFileId = photoFileId;

    public void SetDescription(EventDescription description)
    {
        ArgumentNullException.ThrowIfNull(description);
        _description = description;
    }

    public void SetPeople(PeopleCount people)
    {
        ArgumentNullException.ThrowIfNull(people);
        _people = people;
    }

    public void SetGroupLink(GroupLink link)
    {
        ArgumentNullException.ThrowIfNull(link);
        _groupLink = link;
    }

    public Result<Event> BuildEvent(long ownerId)
    {
        if (_title is null ||
            _description is null ||
            _category is null ||
            _people is null ||
            _groupLink is null)
        {
            return Result<Event>.Fail(WizardErrors.IncompleteDraft);
        }

        return Event.Create(
            ownerId,
            _title,
            _description,
            _category,
            _people,
            _eventDate,
            _groupLink,
            _photoFileId);
    }
}