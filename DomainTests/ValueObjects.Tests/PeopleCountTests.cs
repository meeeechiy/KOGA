using Domain.Errors;
using Domain.ValueObjects;
using NUnit.Framework;

namespace DomainTests.ValueObjects.Tests;

[TestFixture]
public class PeopleCountTests
{
    [TestCase("2", 2)]
    [TestCase("15", 15)]
    [TestCase("30", 30)]
    [TestCase("   10   ", 10)]
    [TestCase("005", 5)]
    public void Create_ValidCount_ReturnsSuccess(string count, int expectedCount)
    {
        var result = PeopleCount.Create(count);
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Value, Is.EqualTo(expectedCount));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ")]
    [TestCase("abc")]
    [TestCase("5a")]
    [TestCase("2.5")]
    [TestCase("-5")]
    [TestCase("+5")]
    [TestCase("1 5")]
    [TestCase("５")]
    public void Create_InvalidFormat_ReturnsFailure(string? count)
    {
        var result = PeopleCount.Create(count);
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EventErrors.InvalidPeopleCount));
    }

    [TestCase("0")]
    [TestCase("1")]
    [TestCase("31")]
    [TestCase("100")]
    [TestCase("2147483648")]
    public void Create_CountOutOfRange_ReturnsFailure(string count)
    {
        var result = PeopleCount.Create(count);
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EventErrors.InvalidPeopleCount));
    }
}