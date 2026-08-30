using Microsoft.Extensions.DependencyInjection;
using NetPub.AzureServiceBus.IntegrationTests.Infrastructure;
using NetPub.AzureServiceBus.IntegrationTests.Messaging;
using NetPub.InMemory.Subscribing;

namespace NetPub.AzureServiceBus.IntegrationTests;

/// <summary>
/// End to end delivery through generated queue subscribers and in-memory subscriber resolution.
/// </summary>
[Collection(NetPubEmulatorCollection.Name)]
public sealed class GeneratedQueueMessagingTests(NetPubEmulatorFixture fixture)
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
    public async Task InMemorySubscriber_ShouldBeResolvedAndHandleMessage()
    {
        var message = new InventoryChangedMessage(
            Guid.NewGuid().ToString("N"),
            "integration-tests",
            new InventoryChangedPayload { Sku = "SKU-1", Quantity = 12 });
        var delivery = fixture.Recorder.WaitForAsync<InventoryChangedMessage>(
            nameof(InventoryChangedSubscriber),
            message.Id,
            DeliveryTimeout);

        using var scope = fixture.Services.CreateScope();
        var subscriber = scope.ServiceProvider
            .GetRequiredService<
                IInMemorySubscriber<InventoryChangedMessage, InventoryChangedPayload>>();
        await subscriber.HandleAsync(message);

        Assert.Equal(message, await delivery);
    }

    [Fact]
    public async Task InMemoryPublisher_ShouldDispatchToGeneratedSubscriber()
    {
        var message = new InventoryChangedMessage(
            Guid.NewGuid().ToString("N"),
            "integration-tests",
            new InventoryChangedPayload { Sku = "SKU-2", Quantity = 8 });
        var delivery = fixture.Recorder.WaitForAsync<InventoryChangedMessage>(
            nameof(InventoryChangedSubscriber),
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
}
