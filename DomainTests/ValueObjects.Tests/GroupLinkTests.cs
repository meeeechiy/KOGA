using Domain.Errors;
using Domain.ValueObjects;
using NUnit.Framework;

namespace DomainTests.ValueObjects.Tests;

[TestFixture]
public class GroupLinkTests
{
    [TestCase("https://t.me/koga")]
    [TestCase("https://telegram.me/koga")]
    [TestCase("https://t.me/+AbC123")]
    [TestCase("https://t.me/joinchat/AbC123")]
    [TestCase("https://t.me/koga_group")]
    public void Create_ValidLink_ReturnsSuccess(string link)
    {
        var result = GroupLink.Create(link);
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Value, Is.EqualTo(link));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ")]
    [TestCase("koga")]
    [TestCase("t.me/koga")]
    [TestCase("http://t.me/koga")]
    [TestCase("https://google.com/koga")]
    [TestCase("https://t.me/")]
    [TestCase("https://t.me")]
    [TestCase("https://tneme/koga")]
    [TestCase("https://t.me/koga     group")]
    [TestCase("https://t.me/группа")]
    [TestCase("https://t.me/@koga")]
    public void Create_InvalidLink_ReturnsFailure(string? link)
    {
        var result = GroupLink.Create(link);
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EventErrors.InvalidGroupLink));
    }

    [Test]
    public void Create_LinkWithSpaces_TrimsLink()
    {
        var link = "   https://t.me/koga   ";
        var result = GroupLink.Create(link);
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Value, Is.EqualTo("https://t.me/koga"));
    }
}