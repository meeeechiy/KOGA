using System.Globalization;
using Domain.Errors;
using Domain.ValueObjects;
using NUnit.Framework;

namespace DomainTests.ValueObjects.Tests;

[TestFixture]
public class EventDateTests
{
    [TestCase("dd.MM.yyyy")]
    [TestCase("yyyy-MM-dd")]
    [TestCase("dd.MM.yy")]
    public void Create_ValidFormat_ReturnsSuccess(string format)
    {
        var expectedDate = DateOnly.FromDateTime(DateTime.Now).AddDays(10);
        var raw = expectedDate.ToString(format, CultureInfo.InvariantCulture);
        var result = EventDate.Create(raw);
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Value, Is.EqualTo(expectedDate));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ")]
    [TestCase("abc")]
    [TestCase("31.02.2028")]
    [TestCase("29.02.2027")]
    [TestCase("32.01.2028")]
    [TestCase("15.13.2028")]
    [TestCase("2028/12/25")]
    public void Create_InvalidDate_ReturnsFailure(string? raw)
    {
        var result = EventDate.Create(raw);
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EventErrors.InvalidDate));
    }

    [Test]
    public void Create_PastDate_ReturnsFailure()
    {
        var yesterday = DateTime.Now.AddDays(-1).ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
        var result = EventDate.Create(yesterday);
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EventErrors.DateInPast));
    }

    [Test]
    public void Create_Today_ReturnsSuccess()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var raw = today.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
        var result = EventDate.Create(raw);
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Value, Is.EqualTo(today));
    }

    [Test]
    public void Create_DateWithSpaces_ReturnsSuccess()
    {
        var expectedDate = DateOnly.FromDateTime(DateTime.Now).AddDays(10);
        var raw = "   " + expectedDate.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture) + "   ";
        var result = EventDate.Create(raw);
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Value, Is.EqualTo(expectedDate));
    }

    [Test]
    public void Restore_PastDate_RestoresSuccessfully()
    {
        var yesterday = DateOnly.FromDateTime(DateTime.Now).AddDays(-1);
        var result = EventDate.Restore(yesterday);
        Assert.That(result.Value, Is.EqualTo(yesterday));
        Assert.That(result.IsPast(), Is.True);
    }

    [TestCase(-1, true)]
    [TestCase(0, false)]
    [TestCase(1, false)]
    public void IsPast_ReturnsExpectedResult(int daysOffset, bool expected)
    {
        var date = DateOnly.FromDateTime(DateTime.Now).AddDays(daysOffset);
        var eventDate = EventDate.Restore(date);
        Assert.That(eventDate.IsPast(), Is.EqualTo(expected));
    }

    [Test]
    public void ToString_ReturnsRussianDate()
    {
        var eventDate = EventDate.Restore(new DateOnly(2028, 12, 25));
        Assert.That(eventDate.ToString(), Is.EqualTo("25 декабря 2028"));
    }
}