using Application.Repositories;
using Domain.Entities;
using Domain.helpers;
using Domain.ValueObjects;

namespace Application;

public record WizardInput(
    string? Text = null,
    string? PhotoFileId = null,
    bool HasPhoto = false,
    int? CategoryIndex = null,
    bool IsSkip = false);

public interface IWizardStep
{
    int Order { get; }
    WizardStepKey Key { get; }
    string DisplayName { get; }
    string PromptHtml { get; }
    bool IsSkippable { get; }
    Error? TryApplyToDraft(WizardDraft draft, WizardInput input);
    Error? TryApplyToEvent(Event ev, WizardInput input);
}

public interface IWizardStep<T> : IWizardStep
{
    Result<T> Parse(WizardInput input);
    void ApplyToDraft(WizardDraft draft, T value);
    void ApplyToEvent(Event ev, T value);
}

public abstract class WizardStep<T> : IWizardStep<T>
{
    public abstract int Order { get; }
    public abstract WizardStepKey Key { get; }
    public abstract string DisplayName { get; }
    public abstract string PromptHtml { get; }
    public virtual bool IsSkippable => false;

    public abstract Result<T> Parse(WizardInput input); 
    public abstract void ApplyToDraft(WizardDraft draft, T value);
    public abstract void ApplyToEvent(Event ev, T value);

    public Error? TryApplyToDraft(WizardDraft draft, WizardInput input)
    {
        var parsed = Parse(input);
        if (parsed.IsFailure) return parsed.Error;
        ApplyToDraft(draft, parsed.Value);
        return null;
    }

    public Error? TryApplyToEvent(Event ev, WizardInput input)
    {
        var parsed = Parse(input);
        if (parsed.IsFailure) return parsed.Error;
        ApplyToEvent(ev, parsed.Value);
        return null;
    }
}

public class TitleStep : WizardStep<EventTitle>
{
    public override int Order => 1;
    public override WizardStepKey Key => WizardStepKey.Title;
    public override string DisplayName => "Название";
    public override string PromptHtml => $"📝 Введи <b>название</b> мероприятия (до {EventTitle.MaxLength} символов).";

    public override Result<EventTitle> Parse(WizardInput input) => EventTitle.Create(input.Text);
    public override void ApplyToDraft(WizardDraft d, EventTitle v) => d.SetTitle(v);
    public override void ApplyToEvent(Event e, EventTitle v) => e.ChangeTitle(v);
}

public class CategoryStep : WizardStep<Category>
{
    public override int Order => 2;
    public override WizardStepKey Key => WizardStepKey.Category;
    public override string DisplayName => "Категория";
    public override string PromptHtml => "🏷 Выбери <b>категорию</b> мероприятия.";

    public override Result<Category> Parse(WizardInput input) =>
        input.CategoryIndex.HasValue
            ? Category.FromIndex(input.CategoryIndex.Value)
            : Result<Category>.Fail(Error.Validation("Category", "Выбери категорию кнопками ниже."));

    public override void ApplyToDraft(WizardDraft d, Category v) => d.SetCategory(v);
    public override void ApplyToEvent(Event e, Category v) => e.ChangeCategory(v);
}

public class DateStep : WizardStep<EventDate?>
{
    public override int Order => 3;
    public override WizardStepKey Key => WizardStepKey.Date;
    public override string DisplayName => "Дата";
    public override string PromptHtml => "📅 Введи <b>дату</b> в формате ДД.ММ.ГГГГ, например 25.12.2026.";
    public override bool IsSkippable => true;

    public override Result<EventDate?> Parse(WizardInput input) =>
        input.IsSkip
            ? Result<EventDate?>.Ok(null)
            : EventDate.Create(input.Text).Map<EventDate?>(x => x);

    public override void ApplyToDraft(WizardDraft d, EventDate? v) => d.SetDate(v);
    public override void ApplyToEvent(Event e, EventDate? v) => e.ChangeDate(v);
}

public class PhotoStep : WizardStep<string?>
{
    public override int Order => 4;
    public override WizardStepKey Key => WizardStepKey.Photo;
    public override string DisplayName => "Фото";
    public override string PromptHtml => "📷 Отправь <b>фото</b> мероприятия.";
    public override bool IsSkippable => true;

    public override Result<string?> Parse(WizardInput input)
    {
        if (input.IsSkip) return Result<string?>.Ok(null);
        if (!input.HasPhoto || string.IsNullOrWhiteSpace(input.PhotoFileId))
            return Result<string?>.Fail(Error.Validation("Photo",
                "Отправь именно фото (не файлом) или нажми «Пропустить»."));
        return Result<string?>.Ok(input.PhotoFileId);
    }

    public override void ApplyToDraft(WizardDraft d, string? v) => d.SetPhoto(v);
    public override void ApplyToEvent(Event e, string? v) => e.ChangePhotoFileId(v);
}

public class DescriptionStep : WizardStep<EventDescription>
{
    public override int Order => 5;
    public override WizardStepKey Key => WizardStepKey.Description;
    public override string DisplayName => "Описание";
    public override string PromptHtml => $"💬 Напиши <b>описание</b>: что будете делать, кого ждёте (до {EventDescription.MaxLength} символов).";

    public override Result<EventDescription> Parse(WizardInput input) => EventDescription.Create(input.Text);
    public override void ApplyToDraft(WizardDraft d, EventDescription v) => d.SetDescription(v);
    public override void ApplyToEvent(Event e, EventDescription v) => e.ChangeDescription(v);
}

public class PeopleStep : WizardStep<PeopleCount>
{
    public override int Order => 6;
    public override WizardStepKey Key => WizardStepKey.People;
    public override string DisplayName => "Участники";
    public override string PromptHtml => $"👥 Сколько будет <b>человек</b>? Введи число от {PeopleCount.MinValue} до {PeopleCount.MaxValue}.";

    public override Result<PeopleCount> Parse(WizardInput input) => PeopleCount.Create(input.Text);
    public override void ApplyToDraft(WizardDraft d, PeopleCount v) => d.SetPeople(v);
    public override void ApplyToEvent(Event e, PeopleCount v) => e.ChangePeopleCount(v);
}

public class GroupStep : WizardStep<GroupLink>
{
    public override int Order => 7;
    public override WizardStepKey Key => WizardStepKey.Group;
    public override string DisplayName => "Ссылка на группу";
    public override string PromptHtml => "🔗 Пришли <b>ссылку на Telegram-группу</b> (https://t.me/...).";

    public override Result<GroupLink> Parse(WizardInput input) => GroupLink.Create(input.Text);
    public override void ApplyToDraft(WizardDraft d, GroupLink v) => d.SetGroupLink(v);
    public override void ApplyToEvent(Event e, GroupLink v) => e.ChangeGroupLink(v);
}

public enum WizardStatus
{
    NextStep,
    Created,
    Updated,
    ValidationFailed,
    NotFound,
    Inactive
}

public record WizardOutcome(
    WizardStatus Status,
    IWizardStep? NextStep = null,
    Event? UpdatedEvent = null,
    string? Error = null);

public class WizardEngine
{
    private readonly IReadOnlyList<IWizardStep> _ordered;
    private readonly IReadOnlyDictionary<WizardStepKey, IWizardStep> _byKey;
    private readonly IStateStore _states;
    private readonly IEventRepository _events;

    public WizardEngine(IEnumerable<IWizardStep> steps, IStateStore states, IEventRepository events)
    {
        _ordered = steps.OrderBy(s => s.Order).ToList();
        _byKey = _ordered.ToDictionary(s => s.Key);
        _states = states;
        _events = events;
    }

    public IReadOnlyList<IWizardStep> OrderedSteps => _ordered;

    public IWizardStep StartCreate(long userId)
    {
        var session = _states.GetOrCreate(userId);
        var first = _ordered[0];
        session.StartWizard(WizardDraft.ForCreate(first.Key));
        return first;
    }

    public async Task<Result<IWizardStep>> StartEditAsync(long userId, long eventId, WizardStepKey stepKey,
        CancellationToken ct = default)
    {
        var ev = await _events.GetByIdAsync(eventId, ct);
        if (ev is null || !ev.IsOwnedBy(userId))
            return Result<IWizardStep>.Fail(Error.NotFound("Event", "Мероприятие не найдено."));

        if (!_byKey.TryGetValue(stepKey, out var step))
            return Result<IWizardStep>.Fail(Error.Validation("Step", "Неизвестное поле."));

        _states.GetOrCreate(userId).StartWizard(WizardDraft.ForEdit(eventId, stepKey));
        return Result<IWizardStep>.Ok(step);
    }

    public IWizardStep? CurrentStep(long userId)
    {
        var step = _states.GetOrCreate(userId).Wizard?.Step;
        return step.HasValue ? _byKey.GetValueOrDefault(step.Value) : null;
    }

    public async Task<WizardOutcome> ProcessAsync(long userId, WizardInput input, CancellationToken ct = default)
    {
        var session = _states.GetOrCreate(userId);
        var draft = session.Wizard;
        if (draft is null || !_byKey.TryGetValue(draft.Step, out var step) ||
            (input.IsSkip && !step.IsSkippable))
            return new WizardOutcome(WizardStatus.Inactive);

        var key = draft.Step;

        if (draft.EditEventId.HasValue)
        {
            var ev = await _events.GetByIdAsync(draft.EditEventId.Value, ct);
            if (ev is null || !ev.IsOwnedBy(userId))
            {
                session.ClearWizard();
                return new WizardOutcome(WizardStatus.NotFound);
            }

            var editErr = step.TryApplyToEvent(ev, input);
            if (editErr is not null)
                return new WizardOutcome(WizardStatus.ValidationFailed, Error: editErr.Message);

            session.ClearWizard();
            await _events.UpdateAsync(ev, ct);
            return new WizardOutcome(WizardStatus.Updated, UpdatedEvent: ev);
        }

        var draftErr = step.TryApplyToDraft(draft, input);
        if (draftErr is not null)
            return new WizardOutcome(WizardStatus.ValidationFailed, Error: draftErr.Message);

        var idx = _ordered.Select((s, i) => (s.Key, i)).First(x => x.Key == key).i;
        if (idx < _ordered.Count - 1)
        {
            var next = _ordered[idx + 1];
            draft.MoveTo(next.Key);
            return new WizardOutcome(WizardStatus.NextStep, NextStep: next);
        }

        var created = draft.BuildEvent(userId);
        if (created.IsFailure)
            return new WizardOutcome(WizardStatus.ValidationFailed, Error: created.Error!.Message);

        await _events.AddAsync(created.Value, ct);
        session.ClearWizard();
        return new WizardOutcome(WizardStatus.Created);
    }
}