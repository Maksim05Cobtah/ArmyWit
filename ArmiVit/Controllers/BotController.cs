using Microsoft.AspNetCore.Mvc;
using Telegram.Bot;
using Telegram.Bot.Types;

[ApiController]
[Route("api/bot")]
public class BotController(
    ITelegramBotClient botClient,
    IConfiguration configuration) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Post(
        [FromBody] Update update,
        [FromHeader(Name = "X-Telegram-Bot-Api-Secret-Token")] string? secretToken,
        CancellationToken cancellationToken)
    {
        var expectedSecret = configuration["TelegramBot:SecretToken"];
        if (!string.IsNullOrEmpty(expectedSecret) && secretToken != expectedSecret)
        {
            return Unauthorized();
        }

        if (update.Message is { Text: { } text } message)
        {
            var reply = text == "/start"
                ? "Привіт! Бот підключений до ASP.NET."
                : $"Ви написали: {text}";

            await botClient.SendMessage(
                chatId: message.Chat.Id,
                text: reply,
                cancellationToken: cancellationToken);
        }

        return Ok();
    }
}