using NetPub.Contracts.Messaging;
using NetPub.RabbitMq.IntegrationTests.Infrastructure;

namespace NetPub.RabbitMq.IntegrationTests.Messaging;

[HandlesMessage<PaymentAttemptedMessage>]
[Retry(MaxAttempts, InitialDelayMilliseconds = 10, MaxDelayMilliseconds = 20)]
public sealed partial class PaymentAttemptedSubscriber(MessageRecorder recorder)
{
    public const int MaxAttempts = 3;

    public ValueTask HandleAsync(
        PaymentAttemptedMessage message,
        CancellationToken cancellationToken = default)
    {
        var attempt = recorder.CountAttempt(nameof(PaymentAttemptedSubscriber), message.Id);
        if (attempt <= message.Payload.FailuresBeforeSuccess)
        {
            throw new InvalidOperationException($"Payment attempt {attempt} failed.");
        }

        recorder.Record(nameof(PaymentAttemptedSubscriber), message.Id, message);

        return ValueTask.CompletedTask;
    }
}