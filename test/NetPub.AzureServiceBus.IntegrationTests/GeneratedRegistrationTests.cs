using Microsoft.Extensions.DependencyInjection;
using NetPub.AzureServiceBus.IntegrationTests.Infrastructure;
using NetPub.AzureServiceBus.IntegrationTests.Messaging;
using NetPub.AzureServiceBus.Subscribing;
using NetPub.Contracts.Shared;
using NetPub.InMemory.Subscribing;

namespace NetPub.AzureServiceBus.IntegrationTests;

/// <summary>
/// Asserts the shape of the code emitted by the generators: the static members implementing
/// <see cref="ISubscriber"/> and the container registrations produced by <c>AddNetPub</c>.
/// </summary>
[Collection(NetPubEmulatorCollection.Name)]
public sealed class GeneratedRegistrationTests(NetPubEmulatorFixture fixture)
{
    [Fact]
    public void GeneratedSubscriber_ShouldImplementSubscriberInterface()
    {
        Assert.IsAssignableFrom<ISubscriber<OrderCreatedMessage, OrderCreatedPayload>>(
            fixture.Services
                .CreateScope()
                .ServiceProvider
                .GetRequiredService<ISubscriber<OrderCreatedMessage, OrderCreatedPayload>>());
        Assert.IsAssignableFrom<
            IInMemorySubscriber<InventoryChangedMessage, InventoryChangedPayload>>(
            fixture.Services
                .CreateScope()
                .ServiceProvider
                .GetRequiredService<
                    IInMemorySubscriber<InventoryChangedMessage, InventoryChangedPayload>>());
    }

    [Fact]
    public void GeneratedSubscriber_ShouldExposeDeclaredMetadata()
    {
        Assert.Equal(typeof(OrderCreatedMessage), OrderCreatedSubscriber.GetMessageType());
        Assert.Equal(SubscriberTransport.Queue, OrderCreatedSubscriber.GetTransport());
        Assert.Equal(1, OrderCreatedSubscriber.GetSubscriberCount());

        Assert.Equal(typeof(CustomerRegisteredMessage), CustomerAuditSubscriber.GetMessageType());
        Assert.Equal(SubscriberTransport.Topic, CustomerAuditSubscriber.GetTransport());
        Assert.Equal(4, CustomerAuditSubscriber.GetSubscriberCount());

        Assert.Equal(typeof(InventoryChangedMessage), InventoryChangedSubscriber.GetMessageType());
        Assert.Equal(SubscriberTransport.Memory, InventoryChangedSubscriber.GetTransport());
        Assert.Equal(1, InventoryChangedSubscriber.GetSubscriberCount());
    }

    [Fact]
    public void AddNetPub_ShouldRegisterEverySubscriberDeclaredInTheAssembly()
    {
        var implementationTypes = fixture.Configuration.SubscriberConfigurations
            .Select(configuration => configuration.GetImplementationType())
            .ToArray();

        Assert.Contains(typeof(OrderCreatedSubscriber), implementationTypes);
        Assert.Contains(typeof(CustomerAuditSubscriber), implementationTypes);
        Assert.Contains(typeof(CustomerWelcomeSubscriber), implementationTypes);
        Assert.Contains(typeof(AlertSubscriber), implementationTypes);

        var inMemoryImplementationTypes = fixture.InMemoryConfiguration
            .SubscriberConfigurations
            .Select(configuration => configuration.GetImplementationType())
            .ToArray();

        Assert.Equal([typeof(InventoryChangedSubscriber)], inMemoryImplementationTypes);
    }

    [Fact]
    public void AddNetPub_ShouldResolveEverySubscriberBoundToTheSameMessage()
    {
        using var scope = fixture.Services.CreateScope();

        var subscribers = scope.ServiceProvider
            .GetServices<ISubscriber<CustomerRegisteredMessage, CustomerRegisteredPayload>>()
            .Select(subscriber => subscriber.GetType())
            .ToArray();

        Assert.Equal(
            [typeof(CustomerAuditSubscriber), typeof(CustomerWelcomeSubscriber)],
            subscribers.OrderBy(type => type.Name));
    }

    [Fact]
    public void AddNetPub_ShouldMapEveryMessageTypeToItsEntity()
    {
        Assert.Equal(
            OrderCreatedQueueConfiguration.QueueName,
            fixture.Configuration.QueueNamesByMessageType[typeof(OrderCreatedMessage)]);
        var inMemoryRegistration = Assert.Single(
            fixture.InMemoryConfiguration.SubscriberConfigurations);
        Assert.Equal(
            typeof(InventoryChangedMessage),
            inMemoryRegistration.GetMessageType());
        Assert.Equal(SubscriberTransport.Memory, inMemoryRegistration.GetTransport());
        Assert.Equal(
            CustomerRegisteredTopicConfiguration.TopicName,
            fixture.Configuration.TopicNamesByMessageType[typeof(CustomerRegisteredMessage)]);
        Assert.Equal(
            nameof(TelemetryMessage),
            fixture.Configuration.TopicNamesByMessageType[typeof(TelemetryMessage)]);
        Assert.Equal(
            nameof(AlertMessage),
            fixture.Configuration.TopicNamesByMessageType[typeof(AlertMessage)]);
    }

    [Fact]
    public void AddNetPub_ShouldPropagateSubscriberCountToRegistration()
    {
        var registration = fixture.Configuration.SubscriberConfigurations
            .Single(configuration =>
                configuration.GetImplementationType() == typeof(CustomerAuditSubscriber));

        Assert.Equal(4, registration.GetSubscriberCount());
        Assert.Equal(
            CustomerAuditSubscriptionConfiguration.SubscriptionName,
            registration.GetSubscriptionConfiguration()!.SubscriptionName);
    }
}
