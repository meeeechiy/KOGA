using Domain.Errors;
using Domain.ValueObjects;
using NUnit.Framework;

namespace DomainTests.ValueObjects.Tests;

[TestFixture]
public class CategoryTests
{
    [TestCase(0, "Настольные игры")]
    [TestCase(1, "Спорт")]
    [TestCase(2, "Культура")]
    [TestCase(3, "Общение")]
    [TestCase(4, "Музыка")]
    [TestCase(5, "Прогулки")]
    [TestCase(6, "Компьютерные игры")]
    [TestCase(7, "Вечеринки")]
    public void FromIndex_ValidIndex_ReturnsCorrectCategory(int index, string expectedName)
    {
        var result = Category.FromIndex(index);
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Name, Is.EqualTo(expectedName));
    }

    [TestCase(-1)]
    [TestCase(8)]
    [TestCase(int.MinValue)]
    [TestCase(int.MaxValue)]
    public void FromIndex_InvalidIndex_ReturnsFailure(int index)
    {
        var result = Category.FromIndex(index);
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(CategoryErrors.InvalidIndex));
    }

    [TestCase("Настольные игры", "🎲")]
    [TestCase("Спорт", "⚽")]
    [TestCase("Культура", "🎭")]
    [TestCase("Общение", "☕")]
    [TestCase("Музыка", "🎵")]
    [TestCase("Прогулки", "🌿")]
    [TestCase("Компьютерные игры", "🎮")]
    [TestCase("Вечеринки", "✨")]
    public void FromName_ValidName_ReturnsCorrectCategory(string name, string expectedEmoji)
    {
        var result = Category.FromName(name);
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Name, Is.EqualTo(name));
        Assert.That(result.Value.Emoji, Is.EqualTo(expectedEmoji));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ")]
    [TestCase("категория")]
    [TestCase("спорт")]
    [TestCase(" Спорт ")]
    public void FromName_InvalidName_ReturnsFailure(string? name)
    {
        var result = Category.FromName(name!);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(CategoryErrors.InvalidName));
    }

    [Test]
    public void All_CategoriesCanBeRetrievedByIndexAndName()
    {
        for (var i = 0; i < Category.All.Count; i++)
        {
            var byIndex = Category.FromIndex(i);
            var byName = Category.FromName(Category.All[i].Name);
            Assert.That(byIndex.IsSuccess, Is.True);
            Assert.That(byName.IsSuccess, Is.True);
            Assert.That(byIndex.Value, Is.SameAs(byName.Value));
        }
    }
}