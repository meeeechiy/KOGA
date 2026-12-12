using Domain.helpers;
using Domain.ValueObjects;
using Domain.Errors;

namespace Domain.Entities;

public class Event
{
    public long Id { get; private set; }
    public long OwnerId { get; private set; }
    public EventTitle Title { get; private set; }
    public EventDescription Description { get; private set; }
    public Category Category { get; private set; }
    public PeopleCount PeopleCount { get; private set; }
    public EventDate? Date { get; private set; }
    public GroupLink GroupLink { get; private set; }
    public string? PhotoFileId { get; private set; }

    private Event(long id, long ownerId, EventTitle title, EventDescription description, Category category,
        PeopleCount peopleCount, EventDate? date, GroupLink groupLink, string? photoFileId)
    {
        Id = id;
        OwnerId = ownerId;
        Title = title;
        Description = description;
        Category = category;
        PeopleCount = peopleCount;
        Date = date;
        GroupLink = groupLink;
        PhotoFileId = photoFileId;
    }

    public static Result<Event> Create(long ownerId, EventTitle title, EventDescription description, Category category,
        PeopleCount peopleCount, EventDate? eventDate, GroupLink groupLink, string? photoFileId)
    {
        var validation = ValidateParams(ownerId, title, description, category, peopleCount, groupLink);
        if (validation.IsFailure)
        {
            return Result<Event>.Fail(validation.Error!);
        }
        if (eventDate is not null && eventDate.IsPast())
        {
            return Result<Event>.Fail(EventErrors.DateInPast);
        }

        return Result<Event>.Ok(new Event(0, ownerId, title, description, category, peopleCount, eventDate, groupLink,
            photoFileId));
    }

    public static Result<Event> Restore(long id, long ownerId, EventTitle title, EventDescription description,
        Category category, PeopleCount peopleCount, EventDate? eventDate, GroupLink groupLink, string? photoFileId)
    {
        if (id < 1)
        {
            return Result<Event>.Fail(EventErrors.InvalidId);
        }

        var validation = ValidateParams(ownerId, title, description, category, peopleCount, groupLink);

        if (validation.IsFailure)
        {
            return Result<Event>.Fail(validation.Error!);
        }

        return Result<Event>.Ok(new Event(id, ownerId, title, description, category, peopleCount, eventDate, groupLink,
            photoFileId));
    }

    private static Result ValidateParams(long ownerId, EventTitle? title, EventDescription? description,
        Category? category, PeopleCount? peopleCount, GroupLink? groupLink)
    {
        if (ownerId < 1)
        {
            return Result.Fail(EventErrors.InvalidOwnerId);
        }

        if (title is null)
        {
            return Result.Fail(EventErrors.InvalidTitle);
        }

        if (description is null)
        {
            return Result.Fail(EventErrors.InvalidDescription);
        }

        if (category is null)
        {
            return Result.Fail(EventErrors.InvalidCategory);
        }

        if (peopleCount is null)
        {
            return Result.Fail(EventErrors.InvalidPeopleCount);
        }

        if (groupLink is null)
        {
            return Result.Fail(EventErrors.GroupLinkRequired);
        }

        return Result.Ok();
    }

    public void ChangeTitle(EventTitle title)
    {
        Title = title ?? throw new ArgumentNullException(nameof(title));
    }

    public void ChangeDescription(EventDescription description)
    {
        Description = description ?? throw new ArgumentNullException(nameof(description));
    }

    public void ChangeCategory(Category category)
    {
        Category = category ??  throw new System.ArgumentNullException(nameof(category));
    }

    public void ChangePeopleCount(PeopleCount peopleCount)
    {
        PeopleCount = peopleCount ?? throw new ArgumentNullException(nameof(peopleCount));
    }

    public void ChangeGroupLink(GroupLink groupLink)
    {
        GroupLink = groupLink ?? throw new ArgumentNullException(nameof(groupLink));
    }

    public void ChangePhotoFileId(string? photoFileId)
    {
        PhotoFileId = photoFileId;
    }

    public void ChangeDate(EventDate? date)
    {
        if (date is not null && date.IsPast())
        {
            throw new ArgumentOutOfRangeException(nameof(date));
        }

        Date = date;
    }
    

    public bool IsOwnedBy(long userId) => OwnerId == userId;
}