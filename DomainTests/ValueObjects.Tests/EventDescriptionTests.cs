using Domain.Errors;
using Domain.ValueObjects;
using NUnit.Framework;

namespace DomainTests.ValueObjects.Tests;

[TestFixture]
public class EventDescriptionTests
{
    [TestCase("тест", "тест")]
    [TestCase("   тест   ", "тест")]
    [TestCase("йцу\nqwe", "йцу\nqwe")]
    public void Create_ValidDescription_ReturnsSuccess(string description, string expectedDescription)
    {
        var result = EventDescription.Create(description);
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Value, Is.EqualTo(expectedDescription));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t\n")]
    public void Create_InvalidDescription_ReturnsFailure(string? description)
    {
        var result = EventDescription.Create(description);
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EventErrors.InvalidDescription));
    }

    [TestCase(1)]
    [TestCase(599)]
    [TestCase(600)]
    public void Create_ValidLength_ReturnsSuccess(int length)
    {
        var description = new string('a', length);
        var result = EventDescription.Create(description);
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Value, Is.EqualTo(description));
    }

    [TestCase(601)]
    [TestCase(1000)]
    public void Create_DescriptionTooLong_ReturnsFailure(int length)
    {
        var description = new string('a', length);
        var result = EventDescription.Create(description);
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EventErrors.InvalidDescription));
    }

    [Test]
    public void Create_DescriptionTooLongWithSpaces_ReturnsFailure()
    {
        var description = ' ' + new string('a',600);
        var result = EventDescription.Create(description);
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EventErrors.InvalidDescription));
    }
}