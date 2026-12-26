using System.Collections.Concurrent;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.ReplyMarkups;

public class TelegramPollingService(
    ITelegramBotClient botClient,
    ILogger<TelegramPollingService> logger) : BackgroundService
{
    private const string JoinFightCallbackData = "join_fight_sergiy";
    private const string NiceSongCallbackData = "nice_song";
    private static readonly ConcurrentDictionary<long, byte> KnownChats = new();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await botClient.DeleteWebhook(cancellationToken: stoppingToken);

        botClient.StartReceiving(
            updateHandler: HandleUpdateAsync,
            errorHandler: HandleErrorAsync,
            receiverOptions: new ReceiverOptions { AllowedUpdates = [] },
            cancellationToken: stoppingToken);

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task HandleUpdateAsync(
        ITelegramBotClient client,
        Update update,
        CancellationToken ct)
    {
        // 1. Обробка натискань кнопок під повідомленнями
        if (update.CallbackQuery is { Message: { } callbackMessage } callbackQuery)
        {
            var whoClicked = callbackQuery.From.Username is { } u ? $"@{u}" : callbackQuery.From.FirstName;

            if (callbackQuery.Data == JoinFightCallbackData)
            {
                await client.AnswerCallbackQuery(callbackQuery.Id, "Прийнято!", cancellationToken: ct);
                await client.SendMessage(callbackMessage.Chat.Id, $"{whoClicked}: я з тобов", cancellationToken: ct);
                return;
            }

            if (callbackQuery.Data == NiceSongCallbackData)
            {
                await client.AnswerCallbackQuery(callbackQuery.Id, "Згоден!", cancellationToken: ct);
                await client.SendMessage(callbackMessage.Chat.Id, $"{whoClicked} оцінив: красива пісня 🔥", cancellationToken: ct);
                return;
            }
        }

        // 2. Обробка текстових повідомлень
        if (update.Message is not { Text: { } text } message)
            return;

        var chatId = message.Chat.Id;
        KnownChats.TryAdd(chatId, 0);

        var trimmedText = text.Trim();

        // Команда "Пак"
        if (string.Equals(trimmedText, "Пак", StringComparison.OrdinalIgnoreCase))
        {
            var keyboard = new InlineKeyboardMarkup(
                InlineKeyboardButton.WithCallbackData("Я з тобов", JoinFightCallbackData));

            await client.SendMessage(chatId, "іду бити сергія", replyMarkup: keyboard, cancellationToken: ct);
            return;
        }

        // Команда "лише"
        if (string.Equals(trimmedText, "лише", StringComparison.OrdinalIgnoreCase))
        {
            var keyboard = new InlineKeyboardMarkup(
                InlineKeyboardButton.WithCallbackData("красива пісня", NiceSongCallbackData));

            await client.SendMessage(
                chatId: chatId,
                text: "Белий снег сияет светом чорние глаза осень повернетса летом чорние глаза серий лох хахахахаха чорние глаза.",
                replyMarkup: keyboard,
                cancellationToken: ct);

            return;
        }

        // 3. Розсилка інших повідомлень усім учасникам
        foreach (var targetChatId in KnownChats.Keys)
        {
            if (targetChatId == chatId) continue;

            try
            {
                await client.SendMessage(targetChatId, text, cancellationToken: ct);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Не вдалося надіслати в чат {ChatId}", targetChatId);
            }
        }
    }

    private Task HandleErrorAsync(ITelegramBotClient client, Exception exception, CancellationToken ct)
    {
        logger.LogError(exception, "Помилка Telegram Polling");
        return Task.CompletedTask;
    }
}