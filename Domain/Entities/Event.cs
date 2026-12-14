using Domain.Errors;
using Domain.helpers;
using Domain.ValueObjects;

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

    private Event()
    {
        Title = null!;
        Description = null!;
        Category = null!;
        PeopleCount = null!;
        GroupLink = null!;
    }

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
    //TODO: надо переписать тесты в аппе и удалить рестор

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

    public Result ChangeTitle(EventTitle title)
    {
        if (title is null)
        {
            return Result.Fail(EventErrors.InvalidTitle);
        }

        Title = title;
        return Result.Ok();
    }

    public Result ChangeDescription(EventDescription description)
    {
        if (description is null)
        {
            return Result.Fail(EventErrors.InvalidDescription);
        }

        Description = description;
        return Result.Ok();
    }

    public Result ChangeCategory(Category category)
    {
        if (category is null)
        {
            return Result.Fail(EventErrors.InvalidCategory);
        }

        Category = category;
        return Result.Ok();
    }

    public Result ChangePeopleCount(PeopleCount peopleCount)
    {
        if (peopleCount is null)
        {
            return Result.Fail(EventErrors.InvalidPeopleCount);
        }

        PeopleCount = peopleCount;
        return Result.Ok();
    }

    public Result ChangeGroupLink(GroupLink groupLink)
    {
        if (groupLink is null)
        {
            return Result.Fail(EventErrors.GroupLinkRequired);
        }

        GroupLink = groupLink;
        return Result.Ok();
    }

    public void ChangePhotoFileId(string? photoFileId)
    {
        PhotoFileId = photoFileId;
    }

    public Result ChangeDate(EventDate? date)
    {
        if (date is not null && date.IsPast())
        {
            return Result.Fail(EventErrors.DateInPast);
        }

        Date = date;
        return Result.Ok();
    }

    public bool IsOwnedBy(long userId) => OwnerId == userId;
}
