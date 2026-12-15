using UI.Tests.TestHelpers;

namespace UI.Tests;

[TestFixture]
public sealed class CallbackExtensionsTests
{
    [TestCase("my:42", "my:", true, 42L)]
    [TestCase("del:9999999999", "del:", true, 9999999999L)]
    [TestCase("other:42", "my:", false, 0L)]
    [TestCase("my:abc", "my:", false, 0L)]
    [TestCase("my:", "my:", false, 0L)]
    public void TryParseId_ParsesPrefixAndLong(string data, string prefix, bool expectedOk, long expectedId)
    {
        var cb = UiTestData.Callback(data);

        var ok = cb.TryParseId(prefix, out var id);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ok, Is.EqualTo(expectedOk));
            Assert.That(id, Is.EqualTo(expectedId));
        }
    }

    [TestCase("cat:0", "cat:", true, 0)]
    [TestCase("ccat:5", "ccat:", true, 5)]
    [TestCase("other:5", "cat:", false, 0)]
    [TestCase("cat:abc", "cat:", false, 0)]
    [TestCase("cat:", "cat:", false, 0)]
    [TestCase("cat:99999999999999", "cat:", false, 0)]
    public void TryParseInt_ParsesPrefixAndInt(string data, string prefix, bool expectedOk, int expectedVal)
    {
        var cb = UiTestData.Callback(data);

        var ok = cb.TryParseInt(prefix, out var val);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ok, Is.EqualTo(expectedOk));
            Assert.That(val, Is.EqualTo(expectedVal));
        }
    }
}
