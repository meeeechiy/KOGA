using Application.Sessions;
using Application.Tests.TestHelpers;

namespace Application.Tests.Sessions;

[TestFixture]
public sealed class CategorySelectionTests
{
    [Test]
    public void NewSelection_IsEmpty()
    {
        var selection = new CategorySelection();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(selection.IsEmpty, Is.True);
            Assert.That(selection.Chosen, Is.Empty);
        }
    }

    [Test]
    public void Toggle_WhenCategoryIsNull_ThrowsArgumentNullException()
    {
        var selection = new CategorySelection();

        Assert.That(() => selection.Toggle(null!), Throws.ArgumentNullException);
    }

    [Test]
    public void Toggle_AddsCategoryWhenEmpty_AndRemovesWhenPresent()
    {
        var selection = new CategorySelection();
        var sport = EventTestData.CategoryAt(1);

        selection.Toggle(sport);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(selection.IsEmpty, Is.False);
            Assert.That(selection.Chosen, Does.Contain(sport));
            Assert.That(selection.Chosen, Has.Count.EqualTo(1));
        }

        selection.Toggle(sport);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(selection.IsEmpty, Is.True);
            Assert.That(selection.Chosen, Is.Empty);
        }
    }

    [Test]
    public void Toggle_MultipleCategories_TracksEachIndependently()
    {
        var selection = new CategorySelection();
        var cat0 = EventTestData.CategoryAt(0);
        var cat2 = EventTestData.CategoryAt(2);
        var cat5 = EventTestData.CategoryAt(5);

        selection.Toggle(cat0);
        selection.Toggle(cat2);
        selection.Toggle(cat5);
        selection.Toggle(cat2);

        Assert.That(selection.Chosen, Is.EquivalentTo(new[] { cat0, cat5 }));
    }

    [Test]
    public void Clear_RemovesAllChosenCategories()
    {
        var selection = new CategorySelection();
        selection.Toggle(EventTestData.CategoryAt(0));
        selection.Toggle(EventTestData.CategoryAt(3));

        selection.Clear();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(selection.IsEmpty, Is.True);
            Assert.That(selection.Chosen, Is.Empty);
        }
    }
}
