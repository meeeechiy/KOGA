using Application.Wizard;
using Application.Wizard.WizardSteps;
using Domain.ValueObjects;
using UI.Tests.TestHelpers;

namespace UI.Tests;

[TestFixture]
public sealed class UiFormattingTests
{
    [Test]
    public void Esc_EncodesHtmlAndHandlesNull()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(EventFormatter.Esc(null), Is.EqualTo(string.Empty));
            Assert.That(EventFormatter.Esc("<script>a&b</script>"), Is.EqualTo("&lt;script&gt;a&amp;b&lt;/script&gt;"));
        }
    }

    [Test]
    public void CardText_WithoutPhotoAndWithoutDate_IncludesEmojiAndFallbackDate()
    {
        var ev = UiTestData.RestoreEvent(
            title: "<b>Матч</b>",
            description: "Игра <1>",
            photoFileId: null,
            includeDefaultDate: false);

        var text = EventFormatter.CardText(ev, "\nДоп");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(text, Does.StartWith($"{EventFormatter.Esc(ev.Category.Emoji)} <b>&lt;b&gt;Матч&lt;/b&gt;</b>"));
            Assert.That(text, Does.Contain("Игра &lt;1&gt;"));
            Assert.That(text, Does.Contain("Дата не указана"));
            Assert.That(text, Does.EndWith("\nДоп"));
        }
    }

    [Test]
    public void CardText_WithPhoto_DoesNotPrependEmojiBeforeTitle()
    {
        var ev = UiTestData.RestoreEvent(title: "Матч", photoFileId: "photo_1");

        var text = EventFormatter.CardText(ev);

        Assert.That(text, Does.StartWith("<b>Матч</b>"));
    }

    [Test]
    public void JoinText_EscapesTitle()
    {
        var ev = UiTestData.RestoreEvent(title: "A & B");

        var text = EventFormatter.JoinText(ev);

        Assert.That(text, Does.Contain("«A &amp; B»"));
    }

    [Test]
    public void HomeMenu_ReflectsNotifyFlag()
    {
        var onButtons = UiTestData.FlattenButtons(KogaKeyboards.HomeMenu(true));
        var offButtons = UiTestData.FlattenButtons(KogaKeyboards.HomeMenu(false));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(onButtons.Any(b => b.CallbackData == "menu:notify" && b.Text.Contains("вкл")), Is.True);
            Assert.That(offButtons.Any(b => b.CallbackData == "menu:notify" && b.Text.Contains("выкл")), Is.True);
        }
    }

    [Test]
    public void OwnerAndManageListAndFavorites_ContainExpectedCallbacksAndLinks()
    {
        var ev = UiTestData.RestoreEvent(id: 7, groupLink: "https://t.me/my_group");

        var ownerButtons = UiTestData.FlattenButtons(KogaKeyboards.Owner(ev));
        var manageButtons = UiTestData.FlattenButtons(KogaKeyboards.ManageList([ev]));
        var favButtons = UiTestData.FlattenButtons(KogaKeyboards.Favorites([ev]));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ownerButtons.Any(b => b.Url == "https://t.me/my_group"), Is.True);
            Assert.That(ownerButtons.Select(b => b.CallbackData), Does.Contain("edit:7"));
            Assert.That(ownerButtons.Select(b => b.CallbackData), Does.Contain("del:7"));
            Assert.That(manageButtons.Select(b => b.CallbackData), Does.Contain("new"));
            Assert.That(manageButtons.Select(b => b.CallbackData), Does.Contain("my:7"));
            Assert.That(favButtons.Select(b => b.CallbackData), Does.Contain("fav:7"));
        }
    }

    [Test]
    public void WizardStepKeyboard_HandlesChoiceAndSkippableSteps()
    {
        var categoryKb = UiTestData.FlattenButtons(KogaKeyboards.WizardStep(new CategoryStep(), editing: false));
        var dateCreateKb = UiTestData.FlattenButtons(KogaKeyboards.WizardStep(new DateStep(), editing: false));
        var dateEditKb = UiTestData.FlattenButtons(KogaKeyboards.WizardStep(new DateStep(), editing: true));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(categoryKb.Count(b => b.CallbackData is not null && b.CallbackData.StartsWith("ccat:")),
                Is.EqualTo(Category.All.Count));
            Assert.That(dateCreateKb.Any(b => b.CallbackData == "skip" && b.Text == "Пропустить →"), Is.True);
            Assert.That(dateEditKb.Any(b => b.CallbackData == "skip" && b.Text == "🗑 Очистить"), Is.True);
            Assert.That(dateCreateKb.Any(b => b.CallbackData == "cancel"), Is.True);
        }
    }

    [Test]
    public void CategoryPicker_MarksChosenCategories()
    {
        var chosen = new HashSet<Category> { UiTestData.CategoryAt(0) };

        var buttons = UiTestData.FlattenButtons(KogaKeyboards.CategoryPicker(chosen));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(buttons.Single(b => b.CallbackData == "cat:0").Text, Does.StartWith("✅ "));
            Assert.That(buttons.Single(b => b.CallbackData == "cat:1").Text, Does.Not.StartWith("✅ "));
            Assert.That(buttons.Any(b => b.CallbackData == "go"), Is.True);
        }
    }

    [Test]
    public void FeedCard_TogglesUndoButton()
    {
        var withUndo = UiTestData.FlattenButtons(KogaKeyboards.FeedCard(true));
        var withoutUndo = UiTestData.FlattenButtons(KogaKeyboards.FeedCard(false));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(withUndo.Any(b => b.CallbackData == "undo"), Is.True);
            Assert.That(withoutUndo.Any(b => b.CallbackData == "undo"), Is.False);
        }
    }

    [Test]
    public void WizardStepPresenter_CoversAllWizardSteps()
    {
        foreach (var key in Enum.GetValues<WizardStepKey>())
        {
            Assert.That(WizardStepPresenter.DisplayName(key), Is.Not.Empty);
            Assert.That(WizardStepPresenter.PromptHtml(key), Is.Not.Empty);
        }

        Assert.That(WizardStepPresenter.ChoiceButtons(WizardStepKey.Category), Has.Count.EqualTo(Category.All.Count));
        Assert.That(WizardStepPresenter.ChoiceButtons(WizardStepKey.Title), Is.Empty);
    }
}
