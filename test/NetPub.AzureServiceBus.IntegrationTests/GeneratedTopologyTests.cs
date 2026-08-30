using Azure.Messaging.ServiceBus.Administration;
using NetPub.AzureServiceBus.IntegrationTests.Infrastructure;
using NetPub.AzureServiceBus.IntegrationTests.Messaging;

namespace NetPub.AzureServiceBus.IntegrationTests;

/// <summary>
/// Asserts that the topology created by the generated registration matches what the attributes
/// declare, including implicit entities.
/// </summary>
[Collection(NetPubEmulatorCollection.Name)]
public sealed class GeneratedTopologyTests(NetPubEmulatorFixture fixture)
{
    [Fact]
    public async Task QueueConfigurationAttribute_ShouldCreateConfiguredQueue()
    {
        var queue = await fixture.Administration.GetQueueAsync(
            OrderCreatedQueueConfiguration.QueueName);

        Assert.Equal(OrderCreatedQueueConfiguration.QueueName, queue.Value.Name);
        Assert.Equal(6, queue.Value.MaxDeliveryCount);
        Assert.Equal(TimeSpan.FromSeconds(45), queue.Value.LockDuration);
    }

    [Fact]
    public async Task InMemorySubscriber_ShouldNotCreateAnAzureEntity()
    {
        Assert.False(
            await fixture.Administration.QueueExistsAsync(nameof(InventoryChangedMessage)));
        Assert.False(
            await fixture.Administration.TopicExistsAsync(nameof(InventoryChangedMessage)));
    }

    [Fact]
    public async Task TopicConfigurationAttribute_ShouldCreateConfiguredTopic()
    {
        var topic = await fixture.Administration.GetTopicAsync(
            CustomerRegisteredTopicConfiguration.TopicName);

        Assert.Equal(CustomerRegisteredTopicConfiguration.TopicName, topic.Value.Name);
    }

    [Fact]
    public async Task SubscriberConfigurationAttribute_ShouldCreateConfiguredSubscription()
    {
        var subscription = await fixture.Administration.GetSubscriptionAsync(
            CustomerRegisteredTopicConfiguration.TopicName,
            CustomerAuditSubscriptionConfiguration.SubscriptionName);

        Assert.Equal(
            CustomerRegisteredTopicConfiguration.TopicName,
            subscription.Value.TopicName);
        Assert.Equal(7, subscription.Value.MaxDeliveryCount);
    }

    [Fact]
    public async Task TopicSubscriberWithoutConfiguration_ShouldCreateTopicAndSubscription()
    {
        Assert.True(await fixture.Administration.TopicExistsAsync(nameof(AlertMessage)));
        Assert.True(
            await fixture.Administration.SubscriptionExistsAsync(
                nameof(AlertMessage),
                nameof(AlertMessage)));
    }

    [Fact]
    public async Task TransportAttributeOnMessage_ShouldCreateTopicWithoutSubscription()
    {
        Assert.True(await fixture.Administration.TopicExistsAsync(nameof(TelemetryMessage)));
        Assert.False(
            await fixture.Administration.SubscriptionExistsAsync(
                nameof(TelemetryMessage),
                nameof(TelemetryMessage)));
    }

    [Fact]
    public async Task MultipleSubscribersOnSameTopic_ShouldShareASingleSubscription()
    {
        var subscriptions = new List<SubscriptionProperties>();
        await foreach (var subscription in fixture.Administration.GetSubscriptionsAsync(
                           CustomerRegisteredTopicConfiguration.TopicName))
        {
            subscriptions.Add(subscription);
        }

        Assert.Equal(
            [CustomerAuditSubscriptionConfiguration.SubscriptionName],
            subscriptions.Select(subscription => subscription.SubscriptionName));
    }

    [Fact]
    public async Task MessageWithoutAttributes_ShouldNotCreateAnyEntity()
    {
        Assert.False(await fixture.Administration.QueueExistsAsync(nameof(EscapeHatchMessage)));
        Assert.False(await fixture.Administration.TopicExistsAsync(nameof(EscapeHatchMessage)));
    }
}
