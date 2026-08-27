using NetPub.AzureServiceBus.IntegrationTests.Infrastructure;
using NetPub.AzureServiceBus.IntegrationTests.Messaging;

namespace NetPub.AzureServiceBus.IntegrationTests;

/// <summary>
/// End to end delivery through topics declared by the source generator, including fan out to
/// several subscribers bound to the same message type.
/// </summary>
[Collection(NetPubEmulatorCollection.Name)]
public sealed class GeneratedTopicMessagingTests(NetPubEmulatorFixture fixture)
{
    private static readonly TimeSpan DeliveryTimeout = TimeSpan.FromSeconds(60);

    [Fact]
    public async Task ConfiguredTopic_ShouldDeliverMessageToEverySubscriber()
    {
        var message = new CustomerRegisteredMessage(
            Guid.NewGuid().ToString("N"),
            "integration-tests",
            new CustomerRegisteredPayload
            {
                CustomerId = "CUST-1",
                Email = "customer@example.com"
            });
        var auditDelivery = fixture.Recorder.WaitForAsync<CustomerRegisteredMessage>(
            nameof(CustomerAuditSubscriber),
            message.Id,
            DeliveryTimeout);
        var welcomeDelivery = fixture.Recorder.WaitForAsync<CustomerRegisteredMessage>(
            nameof(CustomerWelcomeSubscriber),
            message.Id,
            DeliveryTimeout);

        await fixture.Publisher.PublishAsync(message);

        Assert.Equal(message, await auditDelivery);
        Assert.Equal(message, await welcomeDelivery);
    }

    [Fact]
    public async Task ImplicitTopic_ShouldDeliverMessageToGeneratedSubscriber()
    {
        var message = new AlertMessage(
            Guid.NewGuid().ToString("N"),
            "integration-tests",
            new AlertPayload { Severity = "high", Description = "disk full" });
        var delivery = fixture.Recorder.WaitForAsync<AlertMessage>(
            nameof(AlertSubscriber),
            message.Id,
            DeliveryTimeout);

        await fixture.Publisher.PublishAsync(message);

        Assert.Equal(message, await delivery);
    }

    [Fact]
    public async Task PublishOnlyTopic_ShouldAcceptMessagesWithoutSubscribers()
    {
        var message = new TelemetryMessage(
            Guid.NewGuid().ToString("N"),
            "integration-tests",
            new TelemetryPayload { Metric = "cpu", Value = 0.75d });

        await fixture.Publisher.PublishAsync(message);
    }

    [Fact]
    public async Task ConfiguredTopic_ShouldDeliverEveryPublishedMessageToEverySubscriber()
    {
        var messages = Enumerable.Range(0, 4)
            .Select(index => new CustomerRegisteredMessage(
                Guid.NewGuid().ToString("N"),
                "integration-tests",
                new CustomerRegisteredPayload
                {
                    CustomerId = $"CUST-{index}",
                    Email = $"customer{index}@example.com"
                }))
            .ToArray();
        var deliveries = messages
            .SelectMany(message => new[]
            {
                fixture.Recorder.WaitForAsync<CustomerRegisteredMessage>(
                    nameof(CustomerAuditSubscriber),
                    message.Id,
                    DeliveryTimeout),
                fixture.Recorder.WaitForAsync<CustomerRegisteredMessage>(
                    nameof(CustomerWelcomeSubscriber),
                    message.Id,
                    DeliveryTimeout)
            })
            .ToArray();

        foreach (var message in messages)
        {
            await fixture.Publisher.PublishAsync(message);
        }

        var handled = await Task.WhenAll(deliveries);

        Assert.Equal(messages.Length * 2, handled.Length);
        Assert.All(handled, message => Assert.Contains(message, messages));
    }
}
