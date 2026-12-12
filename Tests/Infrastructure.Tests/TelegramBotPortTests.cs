using System.Net;
using FakeItEasy;
using Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Requests;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;

namespace Infrastructure.Tests;

[TestFixture]
public class TelegramBotPortTests
{
    private static TelegramBotPort CreatePort(ITelegramBotClient client) =>
        new(client, NullLogger<TelegramBotPort>.Instance);

    [Test]
    public async Task SendTextAsync_WhenForbidden403_ThrowsBotBlockedByUserException()
    {
        var client = A.Fake<ITelegramBotClient>();
        A.CallTo(() => client.SendRequest(
                A<SendMessageRequest>._,
                A<CancellationToken>._))
            .ThrowsAsync(new ApiRequestException("Forbidden: bot was blocked by the user", (int)HttpStatusCode.Forbidden));

        var port = CreatePort(client);

        Assert.ThrowsAsync<BotBlockedByUserException>(async () =>
            await port.SendTextAsync(100, "<b>hi</b>"));
    }

    [Test]
    public async Task SendTextAsync_WhenOtherApiError_RethrowsApiRequestException()
    {
        var client = A.Fake<ITelegramBotClient>();
        A.CallTo(() => client.SendRequest(
                A<SendMessageRequest>._,
                A<CancellationToken>._))
            .ThrowsAsync(new ApiRequestException("Bad Request", (int)HttpStatusCode.BadRequest));

        var port = CreatePort(client);

        Assert.ThrowsAsync<ApiRequestException>(async () =>
            await port.SendTextAsync(100, "text"));
    }

    [Test]
    public async Task SendTextAsync_WithKeyboard_SendsMessageWithMarkup()
    {
        SendMessageRequest? captured = null;
        var client = A.Fake<ITelegramBotClient>();
        A.CallTo(() => client.SendRequest(
                A<SendMessageRequest>._,
                A<CancellationToken>._))
            .Invokes(call => captured = call.GetArgument<SendMessageRequest>(0))
            .Returns(Task.FromResult(new Message()));

        var port = CreatePort(client);
        var kb = BotKeyboard.Of(
            [BotButton.Cb("Кнопка", "act:1"), BotButton.Link("Сайт", "https://example.com")],
            []);

        await port.SendTextAsync(100, "hello", kb);

        Assert.That(captured, Is.Not.Null);
        Assert.That(captured!.ParseMode, Is.EqualTo(ParseMode.Html));
        var markup = captured.ReplyMarkup as InlineKeyboardMarkup;
        Assert.That(markup, Is.Not.Null);
        Assert.That(markup!.InlineKeyboard.Count(), Is.EqualTo(1));
        Assert.That(markup.InlineKeyboard.First().Count(), Is.EqualTo(2));
    }

    [Test]
    public async Task EditTextAsync_WhenApiRequestException_SwallowsException()
    {
        var client = A.Fake<ITelegramBotClient>();
        A.CallTo(() => client.SendRequest(
                A<EditMessageTextRequest>._,
                A<CancellationToken>._))
            .ThrowsAsync(new ApiRequestException("message is not modified", (int)HttpStatusCode.BadRequest));

        var port = CreatePort(client);

        Assert.DoesNotThrowAsync(async () =>
            await port.EditTextAsync(100, 55, "updated"));
    }

    [Test]
    public async Task SafeDeleteAsync_WhenApiRequestException_SwallowsException()
    {
        var client = A.Fake<ITelegramBotClient>();
        A.CallTo(() => client.SendRequest(
                A<DeleteMessageRequest>._,
                A<CancellationToken>._))
            .ThrowsAsync(new ApiRequestException("message to delete not found", (int)HttpStatusCode.BadRequest));

        var port = CreatePort(client);

        Assert.DoesNotThrowAsync(async () =>
            await port.SafeDeleteAsync(100, 55));
    }
}