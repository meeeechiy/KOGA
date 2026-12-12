using Domain.ValueObjects;

namespace Application.Sessions;

public sealed class CategorySelection
{
    private readonly HashSet<Category> _chosen = [];

    public IReadOnlySet<Category> Chosen => _chosen;
    public bool IsEmpty => _chosen.Count == 0;

    public void Toggle(Category category)
    {
        ArgumentNullException.ThrowIfNull(category);
        if (!_chosen.Remove(category))
            _chosen.Add(category);
    }

    public void Clear() => _chosen.Clear();
}