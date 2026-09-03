using Microsoft.Extensions.DependencyInjection;
using NetPub.Contracts.Shared;
using NetPub.RabbitMq.IntegrationTests.Infrastructure;
using NetPub.RabbitMq.IntegrationTests.Messaging;
using NetPub.RabbitMq.Subscribing;

namespace NetPub.RabbitMq.IntegrationTests;

/// <summary>
/// Asserts the shape of the code emitted by the generators for the RabbitMQ provider.
/// </summary>
[Collection(RabbitMqCollection.Name)]
public sealed class GeneratedRegistrationTests(RabbitMqFixture fixture)
{
    [Fact]
    public void GeneratedSubscriber_ShouldImplementRabbitMqSubscriberInterface()
    {
        using var scope = fixture.Services.CreateScope();

        Assert.IsAssignableFrom<IRabbitMqSubscriber<OrderCreatedMessage, OrderCreatedPayload>>(
            scope.ServiceProvider
                .GetRequiredService<IRabbitMqSubscriber<OrderCreatedMessage, OrderCreatedPayload>>());
    }

    [Fact]
    public void GeneratedSubscriber_ShouldExposeDeclaredMetadata()
    {
        Assert.Equal(typeof(OrderCreatedMessage), OrderCreatedSubscriber.GetMessageType());
        Assert.Equal(SubscriberTransport.Queue, OrderCreatedSubscriber.GetTransport());
        Assert.Equal(1, OrderCreatedSubscriber.GetSubscriberCount());

        Assert.Equal(SubscriberTransport.Topic, CustomerAuditSubscriber.GetTransport());
        Assert.Equal(4, CustomerAuditSubscriber.GetSubscriberCount());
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
    }

    [Fact]
    public void AddNetPub_ShouldMapEveryMessageTypeToItsEntity()
    {
        Assert.Equal(
            OrderCreatedQueueConfiguration.QueueName,
            fixture.Configuration.QueuesByMessageType[typeof(OrderCreatedMessage)].Name);
        Assert.Equal(
            CustomerRegisteredTopicConfiguration.TopicName,
            fixture.Configuration.TopicsByMessageType[typeof(CustomerRegisteredMessage)].Name);
        Assert.Equal(
            nameof(TelemetryMessage),
            fixture.Configuration.TopicsByMessageType[typeof(TelemetryMessage)].Name);
        Assert.Equal(
            nameof(AlertMessage),
            fixture.Configuration.TopicsByMessageType[typeof(AlertMessage)].Name);
    }

    [Fact]
    public void AddNetPub_ShouldBindSubscriptionQueueToConfiguredExchange()
    {
        var subscription = fixture.Configuration.SubscriptionConfigurations
            .Single(options => options.Name == CustomerAuditSubscriptionConfiguration.QueueName);

        Assert.Equal(CustomerRegisteredTopicConfiguration.TopicName, subscription.TopicName);
    }
}