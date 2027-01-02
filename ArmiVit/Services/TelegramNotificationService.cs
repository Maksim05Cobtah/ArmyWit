using Telegram.Bot;

namespace ArmiVit.Services
{
    public class TelegramNotificationService
    {
        private readonly ITelegramBotClient _bot;
        private readonly string _chatId;

        public TelegramNotificationService(
            ITelegramBotClient bot,
            IConfiguration configuration)
        {
            _bot = bot;

            _chatId = configuration["TelegramBot:ChatId"]
                ?? throw new Exception("Telegram ChatId не налаштований");
        }

        public async Task SendMessageAsync(string message)
        {
            await _bot.SendMessage(
                chatId: _chatId,
                text: message
            );
        }
    }
}