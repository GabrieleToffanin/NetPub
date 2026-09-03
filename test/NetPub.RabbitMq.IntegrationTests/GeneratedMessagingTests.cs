using NetPub.RabbitMq.IntegrationTests.Infrastructure;
using NetPub.RabbitMq.IntegrationTests.Messaging;

namespace NetPub.RabbitMq.IntegrationTests;

/// <summary>
/// End to end delivery through the generated RabbitMQ registrations: queues, fanout exchanges
/// shared by several subscribers and publish-only exchanges.
/// </summary>
[Collection(RabbitMqCollection.Name)]
public sealed class GeneratedMessagingTests(RabbitMqFixture fixture)
{
    private static readonly TimeSpan DeliveryTimeout = TimeSpan.FromSeconds(60);

    [Fact]
    public async Task ConfiguredQueue_ShouldDeliverMessageToGeneratedSubscriber()
    {
        var message = new OrderCreatedMessage(
            Guid.NewGuid().ToString("N"),
            "integration-tests",
            new OrderCreatedPayload { OrderNumber = "ORD-1", Total = 42.5m });
        var delivery = fixture.Recorder.WaitForAsync<OrderCreatedMessage>(
            nameof(OrderCreatedSubscriber),
            message.Id,
            DeliveryTimeout);

        await fixture.Publisher.PublishAsync(message);

        Assert.Equal(message, await delivery);
    }

    [Fact]
    public async Task ConfiguredQueue_ShouldDeliverEveryPublishedMessage()
    {
        var messages = Enumerable.Range(0, 5)
            .Select(index => new OrderCreatedMessage(
                Guid.NewGuid().ToString("N"),
                "integration-tests",
                new OrderCreatedPayload { OrderNumber = $"ORD-{index}", Total = index }))
            .ToArray();
        var deliveries = messages
            .Select(message => fixture.Recorder.WaitForAsync<OrderCreatedMessage>(
                nameof(OrderCreatedSubscriber),
                message.Id,
                DeliveryTimeout))
            .ToArray();

        foreach (var message in messages)
        {
            await fixture.Publisher.PublishAsync(message);
        }

        Assert.Equal(messages, await Task.WhenAll(deliveries));
    }

    [Fact]
    public async Task ConfiguredTopic_ShouldDeliverMessageToEverySubscriber()
    {
        var message = new CustomerRegisteredMessage(
            Guid.NewGuid().ToString("N"),
            "integration-tests",
            new CustomerRegisteredPayload { CustomerId = "CUST-1", Email = "customer@example.com" });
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
}