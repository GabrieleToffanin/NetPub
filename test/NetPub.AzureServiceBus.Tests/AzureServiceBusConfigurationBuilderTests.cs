using Microsoft.Extensions.DependencyInjection;
using NetPub.AzureServiceBus.Configuration;
using NetPub.AzureServiceBus.Subscribing;
using NetPub.AzureServiceBus.Tests.Stubs;
using NetPub.Contracts.Shared;

namespace NetPub.AzureServiceBus.Tests;

public sealed class AzureServiceBusConfigurationBuilderTests
{
    private const string ConnectionString =
        "Endpoint=sb://test.servicebus.windows.net/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=your_shared_access_key";

    [Fact]
    public void AddQueue_ShouldAssociateMessageTypeWithConfiguredQueue()
    {
        var services = new ServiceCollection();

        services.AddAzureServiceBus(
            ConnectionString,
            builder => builder.AddQueue<SampleMessage, SamplePayload>(
                options => options.Name = "custom-sample-queue"));

        var configuration = GetConfiguration(services);

        Assert.Equal(
            "custom-sample-queue",
            configuration.QueueNamesByMessageType[typeof(SampleMessage)]);
        Assert.Collection(
            configuration.QueueConfigurations,
            options => Assert.Equal("custom-sample-queue", options.Name));
    }

    [Fact]
    public void AddQueue_ShouldRejectDuplicateMessageType()
    {
        var builder = new AzureServiceBusConfigurationBuilder();
        builder.AddQueue<SampleMessage, SamplePayload>(_ => { });

        var exception = Assert.Throws<InvalidOperationException>(
            () => builder.AddQueue<SampleMessage, SamplePayload>(_ => { }));

        Assert.Contains("already registered", exception.Message);
    }

    [Fact]
    public void AddQueue_ShouldInferMessagePayloadType()
    {
        var services = new ServiceCollection();

        services.AddAzureServiceBus(
            ConnectionString,
            builder => builder.AddQueue<SampleMessage>(
                options => options.Name = "inferred-sample-queue"));

        var configuration = GetConfiguration(services);

        Assert.Equal(
            "inferred-sample-queue",
            configuration.QueueNamesByMessageType[typeof(SampleMessage)]);
    }

    [Fact]
    public void AddTopic_ShouldAssociateMessageTypeWithConfiguredTopic()
    {
        var services = new ServiceCollection();

        services.AddAzureServiceBus(
            ConnectionString,
            builder =>
            {
                builder.AddTopic<SampleMessage, SamplePayload>(
                    options => options.Name = "custom-sample-topic");
                builder.AddTopicSubscriber<SampleMessage, SamplePayload, SampleSubscriber>(
                    options => options.SubscriptionName = "sample-subscription");
            });

        var configuration = GetConfiguration(services);

        Assert.Equal(
            "custom-sample-topic",
            configuration.TopicNamesByMessageType[typeof(SampleMessage)]);
        Assert.Collection(
            configuration.TopicConfigurations,
            options => Assert.Equal("custom-sample-topic", options.Name));
        Assert.Collection(
            configuration.SubscriptionConfigurations,
            options =>
            {
                Assert.Equal("custom-sample-topic", options.TopicName);
                Assert.Equal("sample-subscription", options.SubscriptionName);
            });
    }

    [Fact]
    public void AddTopic_ShouldRejectDuplicateMessageType()
    {
        var builder = new AzureServiceBusConfigurationBuilder();
        builder.AddTopic<SampleMessage, SamplePayload>(_ => { });

        var exception = Assert.Throws<InvalidOperationException>(
            () => builder.AddTopic<SampleMessage, SamplePayload>(_ => { }));

        Assert.Contains("already registered", exception.Message);
    }

    [Fact]
    public void AddQueueSubscriber_ShouldRejectDuplicateSubscriber()
    {
        var builder = new AzureServiceBusConfigurationBuilder();
        builder.AddQueueSubscriber<SampleMessage, SamplePayload, SampleSubscriber>();

        var exception = Assert.Throws<InvalidOperationException>(
            () => builder.AddQueueSubscriber<SampleMessage, SamplePayload, SampleSubscriber>());

        Assert.Contains("already registered", exception.Message);
    }

    [Fact]
    public void AddQueueSubscriber_ShouldInferMessageAndPayloadTypes()
    {
        var services = new ServiceCollection();

        services.AddAzureServiceBus(
            ConnectionString,
            builder =>
            {
                builder.AddQueue<SampleMessage>(_ => { });
                builder.AddQueueSubscriber<SampleSubscriber>();
            });

        Assert.Contains(
            services,
            descriptor => descriptor.ServiceType ==
                          typeof(ISubscriber<SampleMessage, SamplePayload>) &&
                          descriptor.ImplementationType == typeof(SampleSubscriber));
    }

    [Fact]
    public void AddQueueSubscriber_ShouldAllowDifferentSubscribersForSameMessageType()
    {
        var services = new ServiceCollection();

        services.AddAzureServiceBus(
            ConnectionString,
            builder =>
            {
                builder.AddQueue<SampleMessage, SamplePayload>(_ => { });
                builder.AddQueueSubscriber<SampleMessage, SamplePayload, SampleSubscriber>();
                builder.AddQueueSubscriber<SampleMessage, SamplePayload, AlternateSubscriber>();
            });

        var subscriberDescriptors = services
            .Where(descriptor =>
                descriptor.ServiceType == typeof(ISubscriber<SampleMessage, SamplePayload>))
            .ToArray();

        Assert.Equal(2, subscriberDescriptors.Length);
        Assert.Contains(
            subscriberDescriptors,
            descriptor => descriptor.ImplementationType == typeof(SampleSubscriber) &&
                          descriptor.Lifetime == ServiceLifetime.Scoped);
        Assert.Contains(
            subscriberDescriptors,
            descriptor => descriptor.ImplementationType == typeof(AlternateSubscriber) &&
                          descriptor.Lifetime == ServiceLifetime.Scoped);
    }

    [Fact]
    public void AddAzureServiceBus_ShouldRejectQueueSubscriberWithoutQueue()
    {
        var services = new ServiceCollection();

        var exception = Assert.Throws<InvalidOperationException>(
            () => services.AddAzureServiceBus(
                ConnectionString,
                builder => builder.AddQueueSubscriber<SampleMessage, SamplePayload, SampleSubscriber>()));

        Assert.Contains("No queue is configured", exception.Message);
    }

    [Fact]
    public void AddAzureServiceBus_ShouldRejectTopicSubscriberWithoutTopic()
    {
        var services = new ServiceCollection();

        var exception = Assert.Throws<InvalidOperationException>(
            () => services.AddAzureServiceBus(
                ConnectionString,
                builder => builder.AddTopicSubscriber<
                    SampleMessage,
                    SamplePayload,
                    SampleSubscriber>()));

        Assert.Contains("No topic is configured", exception.Message);
    }

    [Fact]
    public void AddTopicSubscriber_ShouldRejectNonPositiveSubscriberCount()
    {
        var builder = new AzureServiceBusConfigurationBuilder();

        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => builder.AddTopicSubscriber<
                SampleMessage,
                SamplePayload,
                SampleSubscriber>(0));

        Assert.Equal("subscriberCount", exception.ParamName);
    }

    [Fact]
    public void AddTopicSubscriber_ShouldRegisterOneSubscriptionForMultipleSubscribers()
    {
        var services = new ServiceCollection();

        services.AddAzureServiceBus(
            ConnectionString,
            builder =>
            {
                builder.AddTopic<SampleMessage, SamplePayload>(
                    options => options.Name = "sample-topic");
                builder.AddTopicSubscriber<SampleMessage, SamplePayload, SampleSubscriber>(3);
                builder.AddTopicSubscriber<SampleMessage, SamplePayload, AlternateSubscriber>();
            });

        var configuration = GetConfiguration(services);
        var subscriberDescriptors = services
            .Where(descriptor =>
                descriptor.ServiceType == typeof(ISubscriber<SampleMessage, SamplePayload>))
            .ToArray();

        Assert.Equal(2, subscriberDescriptors.Length);
        Assert.Single(configuration.SubscriptionConfigurations);
        Assert.Equal(
            "sample-topic",
            configuration.SubscriptionConfigurations[0].TopicName);
    }

    [Fact]
    public void AddTopicSubscriber_ShouldInferMessageAndPayloadTypes()
    {
        var services = new ServiceCollection();

        services.AddAzureServiceBus(
            ConnectionString,
            builder =>
            {
                builder.AddTopic<SampleMessage>(
                    options => options.Name = "inferred-sample-topic");
                builder.AddTopicSubscriber<SampleSubscriber>(
                    options => options.SubscriptionName = "inferred-sample-subscription");
            });

        var configuration = GetConfiguration(services);

        Assert.Equal(
            "inferred-sample-topic",
            configuration.TopicNamesByMessageType[typeof(SampleMessage)]);
        Assert.Collection(
            configuration.SubscriptionConfigurations,
            options =>
            {
                Assert.Equal("inferred-sample-topic", options.TopicName);
                Assert.Equal("inferred-sample-subscription", options.SubscriptionName);
            });
    }

    [Fact]
    public void AddQueue_ShouldRejectNullConfiguration()
    {
        var builder = new AzureServiceBusConfigurationBuilder();

        Assert.Throws<ArgumentNullException>(
            () => builder.AddQueue<SampleMessage, SamplePayload>(null!));
    }

    [Fact]
    public void AddTopic_ShouldRejectNullConfiguration()
    {
        var builder = new AzureServiceBusConfigurationBuilder();

        Assert.Throws<ArgumentNullException>(
            () => builder.AddTopic<SampleMessage, SamplePayload>(null!));
    }

    [Fact]
    public void AddSubscriber_ShouldRegisterGeneratedQueueSubscriber()
    {
        var services = new ServiceCollection();

        services.AddAzureServiceBus(
            ConnectionString,
            builder =>
            {
                builder.AddQueue<SampleMessage>(_ => { });
                builder.AddSubscriber<GeneratedQueueSubscriber>();
            });

        var registration = Assert.Single(GetConfiguration(services).SubscriberConfigurations);

        Assert.Equal(typeof(SampleMessage), registration.GetMessageType());
        Assert.Equal(typeof(GeneratedQueueSubscriber), registration.GetImplementationType());
        Assert.Equal(SubscriberTransport.Queue, registration.GetTransport());
    }

    [Fact]
    public void AddSubscriber_ShouldUseGeneratedTopicSubscriberCount()
    {
        var services = new ServiceCollection();

        services.AddAzureServiceBus(
            ConnectionString,
            builder =>
            {
                builder.AddTopic<TopicSampleMessage>(_ => { });
                builder.AddSubscriber<GeneratedTopicSubscriber>();
            });

        var registration = Assert.Single(GetConfiguration(services).SubscriberConfigurations);

        Assert.Equal(SubscriberTransport.Topic, registration.GetTransport());
        Assert.Equal(3, registration.GetSubscriberCount());
    }

    private static AzureServiceBusConfiguration GetConfiguration(IServiceCollection services) =>        services
            .Single(descriptor => descriptor.ServiceType == typeof(AzureServiceBusConfiguration))
            .ImplementationInstance as AzureServiceBusConfiguration
        ?? throw new InvalidOperationException("The Service Bus configuration was not registered.");

    private sealed class AlternateSubscriber : ISubscriber<SampleMessage, SamplePayload>
    {
        public ValueTask HandleAsync(
            SampleMessage message,
            CancellationToken cancellationToken = default) =>
            ValueTask.CompletedTask;
    }
}
