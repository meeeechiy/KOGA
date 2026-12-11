using Domain.Errors;
using Domain.helpers;

namespace Domain.ValueObjects;

public class Category 
{
    private readonly int _index;
    public string Name { get; }
    public string Emoji { get; }

    private Category(int index, string name, string emoji)
    {
        _index = index;
        Name = name;
        Emoji = emoji;
    }

    private static readonly Category BoardGames = new(0, "Настольные игры", "🎲");

    private static readonly Category Sport = new(1, "Спорт", "⚽");

    private static readonly Category Culture = new(2, "Культура", "🎭");

    private static readonly Category Communication = new(3, "Общение", "☕");

    private static readonly Category Music = new(4, "Музыка", "🎵");

    private static readonly Category Walking = new(5, "Прогулки", "🌿");

    private static readonly Category VideoGames = new(6, "Компьютерные игры", "🎮");

    private static readonly Category Parties = new(7, "Вечеринки", "✨");

    public static IReadOnlyList<Category> All { get; } = Array.AsReadOnly(new[] { BoardGames, Sport, Culture, Communication, Music, Walking, VideoGames, Parties });

    public static Result<Category> FromIndex(int index)
    {
        return index >= 0 && index < All.Count ? Result<Category>.Ok(All[index]) : Result<Category>.Fail(CategoryErrors.InvalidIndex);
    }

    public static Result<Category> FromName(string name)
    {
        var category = All.FirstOrDefault(c => c.Name == name);
        if (category == null)
        {
            return Result<Category>.Fail(CategoryErrors.InvalidName);
        }
        return Result<Category>.Ok(category);
    }
}