namespace TixHub.Simulators.Messaging;

internal enum Channel { Email, Sms }

internal sealed record SentMessage(
    Guid MessageId,
    Channel Channel,
    string Recipient,
    string? Subject,
    string Body,
    string? AttachmentFileName,
    int? AttachmentSizeBytes,
    DateTime SentAtUtc);

internal sealed class MessageLog
{
    private readonly Lock _lock = new();
    private readonly List<SentMessage> _messages = [];

    public void Add(SentMessage message)
    {
        lock (_lock)
        {
            _messages.Add(message);
        }
    }

    public IReadOnlyList<SentMessage> List(string? recipient)
    {
        lock (_lock)
        {
            return _messages
                .Where(m => recipient is null || string.Equals(m.Recipient, recipient, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
    }
}