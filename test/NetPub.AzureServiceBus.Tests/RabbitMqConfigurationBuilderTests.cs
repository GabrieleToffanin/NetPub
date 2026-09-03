using Microsoft.Extensions.DependencyInjection;
using NetPub.AzureServiceBus.Tests.Stubs;
using NetPub.Contracts.Shared;
using NetPub.Publishing;
using NetPub.RabbitMq;
using NetPub.RabbitMq.Configuration;
using NetPub.RabbitMq.Publishing;
using NetPub.RabbitMq.Subscribing;

namespace NetPub.AzureServiceBus.Tests;

public sealed class RabbitMqConfigurationBuilderTests
{
    private const string ConnectionString = "amqp://guest:guest@localhost:5672/";

    [Fact]
    public void AddQueue_ShouldAssociateMessageTypeWithConfiguredQueue()
    {
        var services = new ServiceCollection();

        services.AddRabbitMq(
            ConnectionString,
            builder => builder.AddQueue<SampleMessage>(options =>
            {
                options.Name = "custom-sample-queue";
                options.Durable = false;
            }));

        var configuration = GetConfiguration(services);
        var queue = configuration.QueuesByMessageType[typeof(SampleMessage)];

        Assert.Equal("custom-sample-queue", queue.Name);
        Assert.False(queue.Durable);
        Assert.True(configuration.TryGetDestination(typeof(SampleMessage), out var destination));
        Assert.Equal(string.Empty, destination.Exchange);
        Assert.Equal("custom-sample-queue", destination.RoutingKey);
    }

    [Fact]
    public void AddQueue_ShouldRejectDuplicateMessageType()
    {
        var builder = new RabbitMqConfigurationBuilder();
        builder.AddQueue<SampleMessage>(_ => { });

        var exception = Assert.Throws<InvalidOperationException>(
            () => builder.AddQueue<SampleMessage>(_ => { }));

        Assert.Contains("already registered", exception.Message);
    }

    [Fact]
    public void AddTopic_ShouldBindSubscriptionToExchange()
    {
        var services = new ServiceCollection();

        services.AddRabbitMq(
            ConnectionString,
            builder =>
            {
                builder.AddTopic<SampleMessage>(options => options.Name = "custom-sample-exchange");
                builder.AddTopicSubscriber<SampleMessage, SamplePayload, TopicSubscriber>(
                    options => options.Name = "sample-subscription-queue");
            });

        var configuration = GetConfiguration(services);
        var subscription = Assert.Single(configuration.SubscriptionConfigurations);

        Assert.Equal("custom-sample-exchange", subscription.TopicName);
        Assert.Equal("sample-subscription-queue", subscription.Name);
        Assert.True(configuration.TryGetDestination(typeof(SampleMessage), out var destination));
        Assert.Equal("custom-sample-exchange", destination.Exchange);
        Assert.Equal(string.Empty, destination.RoutingKey);
    }

    [Fact]
    public void AddTopic_ShouldDefaultToFanoutExchange()
    {
        var configuration = Build(builder => builder.AddTopic<SampleMessage>(static _ => { }));

        var topic = Assert.Single(configuration.TopicConfigurations);

        Assert.Equal(nameof(SampleMessage), topic.Name);
        Assert.Equal(RabbitMQ.Client.ExchangeType.Fanout, topic.ExchangeType);
        Assert.True(topic.Durable);
    }

    [Fact]
    public void EnsureQueue_ShouldYieldToExplicitQueue()
    {
        var configuration = Build(builder =>
        {
            builder.EnsureQueue<SampleMessage>();
            builder.AddQueue<SampleMessage>(options => options.Name = "explicit-queue");
        });

        Assert.Equal("explicit-queue", configuration.QueuesByMessageType[typeof(SampleMessage)].Name);
        Assert.Single(configuration.QueueConfigurations);
    }

    [Fact]
    public void AddRabbitMq_ShouldRejectQueueSubscriberWithoutQueue()
    {
        var services = new ServiceCollection();

        var exception = Assert.Throws<InvalidOperationException>(
            () => services.AddRabbitMq(
                ConnectionString,
                builder => builder.AddQueueSubscriber<QueueSubscriber>()));

        Assert.Contains("No queue is configured", exception.Message);
    }

    [Fact]
    public void AddRabbitMq_ShouldRejectTopicSubscriberWithoutTopic()
    {
        var services = new ServiceCollection();

        var exception = Assert.Throws<InvalidOperationException>(
            () => services.AddRabbitMq(
                ConnectionString,
                builder => builder.AddTopicSubscriber<TopicSubscriber>()));

        Assert.Contains("No topic is configured", exception.Message);
    }

    [Fact]
    public void AddSubscriber_ShouldRejectMixedTransportsForSameMessage()
    {
        var services = new ServiceCollection();

        var exception = Assert.Throws<InvalidOperationException>(
            () => services.AddRabbitMq(
                ConnectionString,
                builder =>
                {
                    builder.EnsureQueue<SampleMessage>();
                    builder.AddSubscriber<QueueSubscriber>();
                    builder.AddSubscriber<TopicSubscriber>();
                }));

        Assert.Contains("both a queue and a topic", exception.Message);
    }

    [Fact]
    public void AddTopicSubscriber_ShouldRejectNonPositiveSubscriberCount()
    {
        var builder = new RabbitMqConfigurationBuilder();

        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => builder.AddTopicSubscriber<TopicSubscriber>(0));

        Assert.Equal("subscriberCount", exception.ParamName);
    }

    [Fact]
    public void AddRabbitMq_ShouldRegisterInfrastructureAndSubscribers()
    {
        var services = new ServiceCollection();

        services.AddRabbitMq(
            ConnectionString,
            builder =>
            {
                builder.EnsureQueue<SampleMessage>();
                builder.AddSubscriber<QueueSubscriber>();
            });

        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(RabbitMQ.Client.IConnectionFactory));
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(RabbitMqConnectionAccessor));
        Assert.Contains(services, descriptor => descriptor.ImplementationType == typeof(RabbitMqTopologyInitializer));
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(RabbitMqMessageDispatcher));
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IPublisher));
        Assert.Contains(
            services,
            descriptor =>
                descriptor.ServiceType == typeof(IPublishingProvider) &&
                descriptor.ImplementationType == typeof(RabbitMqPublishingProvider));
        Assert.Contains(
            services,
            descriptor =>
                descriptor.ServiceType == typeof(IRabbitMqSubscriber<SampleMessage, SamplePayload>) &&
                descriptor.ImplementationType == typeof(QueueSubscriber) &&
                descriptor.Lifetime == ServiceLifetime.Scoped);
    }

    [Fact]
    public void AddRabbitMq_ShouldRejectBlankConnectionString()
    {
        var services = new ServiceCollection();

        Assert.Throws<ArgumentException>(() => services.AddRabbitMq(" ", static _ => { }));
    }

    [Fact]
    public void QueueOptions_ShouldRejectBlankName()
    {
        var options = new RabbitMqQueueOptions("queue");

        Assert.Throws<ArgumentException>(() => options.Name = string.Empty);
    }

    private static RabbitMqConfiguration Build(Action<RabbitMqConfigurationBuilder> configure)
    {
        var services = new ServiceCollection();
        services.AddRabbitMq(ConnectionString, configure);

        return GetConfiguration(services);
    }

    private static RabbitMqConfiguration GetConfiguration(IServiceCollection services) =>
        services
            .Single(descriptor => descriptor.ServiceType == typeof(RabbitMqConfiguration))
            .ImplementationInstance as RabbitMqConfiguration
        ?? throw new InvalidOperationException("The RabbitMQ configuration was not registered.");

    private sealed class QueueSubscriber : IRabbitMqSubscriber<SampleMessage, SamplePayload>
    {
        public ValueTask HandleAsync(
            SampleMessage message,
            CancellationToken cancellationToken = default) =>
            ValueTask.CompletedTask;
    }

    private sealed class TopicSubscriber : IRabbitMqSubscriber<SampleMessage, SamplePayload>
    {
        public static SubscriberTransport GetTransport() => SubscriberTransport.Topic;

        public ValueTask HandleAsync(
            SampleMessage message,
            CancellationToken cancellationToken = default) =>
            ValueTask.CompletedTask;
    }
}