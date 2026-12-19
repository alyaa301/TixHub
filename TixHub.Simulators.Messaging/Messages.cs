using Microsoft.Extensions.Options;

namespace TixHub.Simulators.Messaging;

internal static class Messages
{
    public sealed record Attachment(string FileName, string ContentBase64);

    public sealed record EmailRequest(string To, string Subject, string Body, Attachment? Attachment);

    public sealed record SmsRequest(string To, string Text);

    public static void MapEndpoints(IEndpointRouteBuilder app)
    {
        app.MapPost("/emails", SendEmail);
        app.MapPost("/sms", SendSms);
        app.MapGet("/messages", (string? recipient, MessageLog log) => Results.Ok(log.List(recipient)));
    }

    private static async Task<IResult> SendEmail(
        EmailRequest request,
        MessageLog log,
        IOptions<SimulatorOptions> options,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.To) || !request.To.Contains('@') || string.IsNullOrWhiteSpace(request.Body))
        {
            return Results.Problem(statusCode: 400, title: "Invalid email",
                detail: "A recipient email address and a body are required.");
        }

        int? attachmentSize = null;
        if (request.Attachment is not null)
        {
            var buffer = new byte[request.Attachment.ContentBase64.Length];
            if (string.IsNullOrWhiteSpace(request.Attachment.FileName)
                || !Convert.TryFromBase64String(request.Attachment.ContentBase64, buffer, out var size))
            {
                return Results.Problem(statusCode: 400, title: "Invalid attachment",
                    detail: "An attachment needs a file name and Base64 content.");
            }

            attachmentSize = size;
        }

        return await SendAsync(log, options.Value, cancellationToken, () => new SentMessage(
            Guid.NewGuid(), Channel.Email, request.To.Trim(), request.Subject, request.Body,
            request.Attachment?.FileName, attachmentSize, DateTime.UtcNow));
    }

    private static async Task<IResult> SendSms(
        SmsRequest request,
        MessageLog log,
        IOptions<SimulatorOptions> options,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.To) || string.IsNullOrWhiteSpace(request.Text))
        {
            return Results.Problem(statusCode: 400, title: "Invalid SMS",
                detail: "A recipient phone number and a text are required.");
        }

        return await SendAsync(log, options.Value, cancellationToken, () => new SentMessage(
            Guid.NewGuid(), Channel.Sms, request.To.Trim(), null, request.Text,
            null, null, DateTime.UtcNow));
    }

    private static async Task<IResult> SendAsync(
        MessageLog log,
        SimulatorOptions settings,
        CancellationToken cancellationToken,
        Func<SentMessage> createMessage)
    {
        await Task.Delay(Random.Shared.Next(settings.MinDelayMs, settings.MaxDelayMs + 1), cancellationToken);

        if (Random.Shared.NextDouble() < settings.FailureRate)
        {
            return Results.Problem(statusCode: 503, title: "Provider error",
                detail: "Temporary problem. The message was not sent; try again later.");
        }

        var message = createMessage();
        log.Add(message);

        return Results.Ok(message);
    }
}