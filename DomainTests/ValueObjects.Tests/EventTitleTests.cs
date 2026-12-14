using Domain.Errors;
using Domain.ValueObjects;
using NUnit.Framework;

namespace DomainTests.ValueObjects.Tests;

[TestFixture]
public class EventTitleTests
{
    [TestCase("         a          ", "a")]
    [TestCase("тест", "тест")]
    public void Create_ValidTitle_ReturnsSuccess(string title,  string expectedTitle)
    {
        var result = EventTitle.Create(title);
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Value, Is.EqualTo(expectedTitle));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t\n")]
    public void Create_InvalidTitle_ReturnsFailure(string? title)
    {
        var result = EventTitle.Create(title);
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EventErrors.InvalidTitle));
    }

    [TestCase(0, false)]
    [TestCase(1, true)]
    [TestCase(64, true)]
    [TestCase(65, true)]
    [TestCase(66, false)]
    public void Create_TitleLength_ReturnsExpectedResult(int length, bool expectedIsSuccess)
    {
        var title = new string('a', length);
        var result = EventTitle.Create(title);
        Assert.That(result.IsSuccess, Is.EqualTo(expectedIsSuccess));
        
    }
}