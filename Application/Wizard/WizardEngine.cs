using Application.Metrics;
using Application.Repositories;
using Application.Sessions;
using Domain.Errors;
using Domain.helpers;

namespace Application.Wizard;

public sealed class WizardEngine
{
    private readonly IReadOnlyList<IWizardStep> _ordered;
    private readonly IReadOnlyDictionary<WizardStepKey, IWizardStep> _byKey;
    private readonly IReadOnlyDictionary<WizardStepKey, IWizardStep> _nextByKey;
    private readonly IStateStore _states;
    private readonly IEventRepository _events;
    private readonly IMetricsTracker _metrics;

    public WizardEngine(
        IEnumerable<IWizardStep> steps,
        IStateStore states,
        IEventRepository events,
        IMetricsTracker? metrics = null)
    {
        _ordered = steps.OrderBy(s => s.Order).ToList();
        if (_ordered.Count == 0)
            throw new ArgumentException("Визард должен содержать хотя бы один шаг.", nameof(steps));

        _byKey = _ordered.ToDictionary(s => s.Key);
        _nextByKey = Enumerable.Range(0, _ordered.Count - 1)
            .ToDictionary(i => _ordered[i].Key, i => _ordered[i + 1]);
        _states = states;
        _events = events;
        _metrics = metrics ?? NullMetricsTracker.Instance;
    }

    public IReadOnlyList<IWizardStep> OrderedSteps => _ordered;

    public IWizardStep StartCreate(long userId)
    {
        var session = _states.GetOrCreate(userId);
        var first = _ordered[0];
        session.StartWizard(new CreateWizardSession(first.Key));
        return first;
    }

    public async Task<Result<IWizardStep>> StartEditAsync(long userId, long eventId, WizardStepKey stepKey,
        CancellationToken ct = default)
    {
        var ev = await _events.GetByIdAsync(eventId, ct);
        if (ev is null)
            return Result<IWizardStep>.Fail(EventErrors.NotFound);
        if (!ev.IsOwnedBy(userId))
            return Result<IWizardStep>.Fail(EventErrors.NotOwner);

        if (!_byKey.TryGetValue(stepKey, out var step))
            return Result<IWizardStep>.Fail(WizardErrors.UnknownStep);

        _states.GetOrCreate(userId).StartWizard(new EditWizardSession(eventId, stepKey));
        return Result<IWizardStep>.Ok(step);
    }

    public IWizardStep? CurrentStep(long userId)
    {
        var step = _states.GetOrCreate(userId).Wizard?.Step;
        return step.HasValue ? _byKey.GetValueOrDefault(step.Value) : null;
    }

    public void Cancel(long userId) => _states.GetOrCreate(userId).ClearWizard();

    public async Task<WizardOutcome> ProcessAsync(long userId, WizardInput input, CancellationToken ct = default)
    {
        var session = _states.GetOrCreate(userId);
        var wizard = session.Wizard;
        if (wizard is null || !_byKey.TryGetValue(wizard.Step, out var step))
            return new WizardOutcome.Inactive();

        if (input is WizardInput.Skip && !step.IsSkippable)
            return new WizardOutcome.ValidationFailed(WizardErrors.StepNotSkippable);

        return wizard switch
        {
            EditWizardSession edit => await ProcessEditAsync(userId, session, edit, step, input, ct),
            CreateWizardSession create => await ProcessCreateAsync(userId, session, create, step, input, ct),
            _ => throw new InvalidOperationException($"Unknown wizard session type: {wizard.GetType().Name}")
        };
    }

    private async Task<WizardOutcome> ProcessEditAsync(
        long userId,
        UserSession session,
        EditWizardSession edit,
        IWizardStep step,
        WizardInput input,
        CancellationToken ct)
    {
        var ev = await _events.GetByIdAsync(edit.EventId, ct);
        if (ev is null || !ev.IsOwnedBy(userId))
        {
            session.ClearWizard();
            return new WizardOutcome.NotFound();
        }

        var editResult = step.ApplyToEvent(ev, input);
        if (editResult.IsFailure)
            return new WizardOutcome.ValidationFailed(editResult.Error!);

        await _events.UpdateAsync(ev, ct);
        session.ClearWizard();
        return new WizardOutcome.Updated(ev);
    }

    private async Task<WizardOutcome> ProcessCreateAsync(
        long userId,
        UserSession session,
        CreateWizardSession create,
        IWizardStep step,
        WizardInput input,
        CancellationToken ct)
    {
        var draftResult = step.ApplyToDraft(create.Draft, input);
        if (draftResult.IsFailure)
            return new WizardOutcome.ValidationFailed(draftResult.Error!);

        if (_nextByKey.TryGetValue(create.Step, out var next))
        {
            create.MoveTo(next.Key);
            return new WizardOutcome.NextStep(next);
        }

        var created = create.Draft.BuildEvent(userId);
        if (created.IsFailure)
            return new WizardOutcome.ValidationFailed(created.Error!);

        var eventId = await _events.AddAsync(created.Value, ct);
        session.ClearWizard();
        await _metrics.TrackAsync(userId, MetricEventType.EventCreated, eventId, ct: ct);
        return new WizardOutcome.Created();
    }
}