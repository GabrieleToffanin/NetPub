using Azure.Messaging.ServiceBus;
using NetPub.AzureServiceBus.IntegrationTests.Infrastructure;
using NetPub.AzureServiceBus.IntegrationTests.Messaging;

namespace NetPub.AzureServiceBus.IntegrationTests;

/// <summary>
/// In-process retries declared with <c>[Retry]</c> and the dead-letter hand-off once they are
/// exhausted.
/// </summary>
[Collection(NetPubEmulatorCollection.Name)]
public sealed class RetryMessagingTests(NetPubEmulatorFixture fixture)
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
        var message = new PaymentAttemptedMessage(
            Guid.NewGuid().ToString("N"),
            "integration-tests",
            new PaymentAttemptedPayload { FailuresBeforeSuccess = int.MaxValue });

        await fixture.Publisher.PublishAsync(message);

        var deadLettered = await WaitForDeadLetterAsync(message.Id);
        Assert.Equal("RetryExhausted", deadLettered.DeadLetterReason);
        Assert.Contains("Payment attempt 3 failed.", deadLettered.DeadLetterErrorDescription);
        Assert.Equal(nameof(PaymentAttemptedMessage), deadLettered.Subject);
        Assert.Equal("integration-tests", deadLettered.ApplicationProperties["netpub.source"]);
        Assert.Equal(message, deadLettered.Body.ToObjectFromJson<PaymentAttemptedMessage>());
        Assert.Equal(
            PaymentAttemptedSubscriber.MaxAttempts,
            fixture.Recorder.GetAttempts(nameof(PaymentAttemptedSubscriber), message.Id));
    }

    private async Task<ServiceBusReceivedMessage> WaitForDeadLetterAsync(string messageId)
    {
        await using var client = new ServiceBusClient(fixture.ConnectionString);
        await using var receiver = client.CreateReceiver(
            PaymentAttemptedQueueConfiguration.QueueName,
            new ServiceBusReceiverOptions { SubQueue = SubQueue.DeadLetter });

        using var timeout = new CancellationTokenSource(DeliveryTimeout);
        while (true)
        {
            var received = await receiver.ReceiveMessageAsync(TimeSpan.FromSeconds(5), timeout.Token);
            if (received is null)
            {
                continue;
            }

            await receiver.CompleteMessageAsync(received, timeout.Token);
            if (received.MessageId == messageId)
            {
                return received;
            }
        }
    }
}