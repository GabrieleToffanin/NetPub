using System.Text.Json;
using NetPub.RabbitMq.IntegrationTests.Infrastructure;
using NetPub.RabbitMq.IntegrationTests.Messaging;
using RabbitMQ.Client;

namespace NetPub.RabbitMq.IntegrationTests;

/// <summary>
/// In-process retries declared with <c>[Retry]</c> and the dead-letter hand-off once they are
/// exhausted.
/// </summary>
[Collection(RabbitMqCollection.Name)]
public sealed class RetryMessagingTests(RabbitMqFixture fixture)
{
    private static readonly TimeSpan DeliveryTimeout = TimeSpan.FromSeconds(60);

    [Fact]
    public async Task RetryingSubscriber_ShouldRetryInProcessUntilItSucceeds()
    {
        var message = new PaymentAttemptedMessage(
            Guid.NewGuid().ToString("N"),
            "integration-tests",
            new PaymentAttemptedPayload { FailuresBeforeSuccess = PaymentAttemptedSubscriber.MaxAttempts - 1 });
        var delivery = fixture.Recorder.WaitForAsync<PaymentAttemptedMessage>(
            nameof(PaymentAttemptedSubscriber),
            message.Id,
            DeliveryTimeout);

        await fixture.Publisher.PublishAsync(message);

        Assert.Equal(message, await delivery);
        Assert.Equal(
            PaymentAttemptedSubscriber.MaxAttempts,
            fixture.Recorder.GetAttempts(nameof(PaymentAttemptedSubscriber), message.Id));
    }

    [Fact]
    public async Task RetryingSubscriber_ShouldDeadLetterMessageOnceAttemptsAreExhausted()
    {
        await using var connection = await new ConnectionFactory { Uri = new Uri(fixture.ConnectionString) }
            .CreateConnectionAsync();
        await using var channel = await connection.CreateChannelAsync();
        await channel.QueueDeclareAsync(
            PaymentAttemptedQueueConfiguration.DeadLetterQueueName,
            durable: true,
            exclusive: false,
            autoDelete: false);

        var message = new PaymentAttemptedMessage(
            Guid.NewGuid().ToString("N"),
            "integration-tests",
            new PaymentAttemptedPayload { FailuresBeforeSuccess = int.MaxValue });

        await fixture.Publisher.PublishAsync(message);

        var deadLettered = await WaitForDeadLetterAsync(channel, message.Id);
        Assert.Equal(message, deadLettered);
        Assert.Equal(
            PaymentAttemptedSubscriber.MaxAttempts,
            fixture.Recorder.GetAttempts(nameof(PaymentAttemptedSubscriber), message.Id));
    }

    private static async Task<PaymentAttemptedMessage> WaitForDeadLetterAsync(IChannel channel, string messageId)
    {
        using var timeout = new CancellationTokenSource(DeliveryTimeout);
        while (true)
        {
            var result = await channel.BasicGetAsync(
                PaymentAttemptedQueueConfiguration.DeadLetterQueueName,
                autoAck: true,
                timeout.Token);
            if (result is not null)
            {
                var deadLettered = JsonSerializer.Deserialize<PaymentAttemptedMessage>(result.Body.Span);
                if (deadLettered?.Id == messageId)
                {
                    return deadLettered;
                }
            }

            await Task.Delay(TimeSpan.FromMilliseconds(100), timeout.Token);
        }
    }
}