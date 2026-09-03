using Microsoft.Extensions.DependencyInjection;
using NetPub.AzureServiceBus.Configuration;
using NetPub.AzureServiceBus.IntegrationTests.Messaging;
using NetPub.AzureServiceBus.Subscribing;
using NetPub.AzureServiceBus.Tests.Stubs;
using NetPub.Contracts.Shared;
using NetPub.InMemory.Configuration;
using NetPub.InMemory.Subscribing;
using NetPub.Publishing;

namespace NetPub.AzureServiceBus.Tests;

public sealed class NetPubRegistrationTests
{
    private const string ConnectionString =
        "Endpoint=sb://test.servicebus.windows.net/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=your_shared_access_key";

    [Fact]
    public void AddNetPub_ShouldRegisterDeclaredEntities()
    {
        var configuration = BuildConfiguration();

        Assert.Equal(
            "generated-sample-queue",
            configuration.QueueNamesByMessageType[typeof(SampleMessage)]);
        Assert.Equal(
            "generated-sample-topic",
            configuration.TopicNamesByMessageType[typeof(TopicSampleMessage)]);
    }

    [Fact]
    public void AddNetPub_ShouldRegisterEntityDeclaredOnMessage()
    {
        var configuration = BuildConfiguration();

        Assert.Equal(
            nameof(BroadcastMessage),
            configuration.TopicNamesByMessageType[typeof(BroadcastMessage)]);
    }

    [Fact]
    public void AddNetPub_ShouldRegisterGeneratedSubscribers()
    {
        var configuration = BuildConfiguration();

        Assert.Collection(
            configuration.SubscriberConfigurations.OrderBy(
                registration => registration.GetImplementationType().Name,
                StringComparer.Ordinal),
            registration =>
            {
                Assert.Equal(
                    typeof(GeneratedQueueSubscriber),
                    registration.GetImplementationType());
                Assert.Equal(SubscriberTransport.Queue, registration.GetTransport());
            },
            registration =>
            {
                Assert.Equal(
                    typeof(GeneratedTopicSubscriber),
                    registration.GetImplementationType());
                Assert.Equal(SubscriberTransport.Topic, registration.GetTransport());
                Assert.Equal(3, registration.GetSubscriberCount());
            },
            registration =>
            {
                // Contributed by NetPub.Tests.ReferencedLibrary through its generated module.
                Assert.Equal(
                    typeof(global::NetPub.Tests.ReferencedLibrary.ReferencedQueueSubscriber),
                    registration.GetImplementationType());
                Assert.Equal(SubscriberTransport.Queue, registration.GetTransport());
            });
    }

    [Fact]
    public void AddNetPub_ShouldApplySubscriptionConfiguration()
    {
        var subscription = Assert.Single(BuildConfiguration().SubscriptionConfigurations);

        Assert.Equal("generated-sample-topic", subscription.TopicName);
        Assert.Equal(5, subscription.MaxDeliveryCount);
    }

    [Fact]
    public void AddNetPub_ShouldInvokeAdditionalConfiguration()
    {
        var services = new ServiceCollection();
        var invoked = false;

        services.AddNetPub(ConnectionString, _ => invoked = true);

        Assert.True(invoked);
    }

    [Fact]
    public void AddNetPub_ShouldRegisterSubscribersForResolution()
    {
        var services = new ServiceCollection();

        services.AddNetPub(ConnectionString);

        Assert.Contains(
            services,
            descriptor => descriptor.ImplementationType == typeof(GeneratedQueueSubscriber));
    }

    [Fact]
    public void AddNetPub_ShouldRegisterInMemorySubscribersSeparately()
    {
        var services = new ServiceCollection();

        services.AddNetPub();

        var configuration = services
                               .Single(descriptor =>
                                   descriptor.ServiceType == typeof(InMemoryConfiguration))
                               .ImplementationInstance as InMemoryConfiguration
                           ?? throw new InvalidOperationException(
                               "The InMemory configuration was not registered.");
        
        Assert.Contains(configuration.SubscriberConfigurations, 
            registration =>
                registration.GetImplementationType() == typeof(GeneratedInMemorySubscriber));

        var registration = configuration.SubscriberConfigurations.FirstOrDefault(registration =>
            registration.GetImplementationType() == typeof(GeneratedInMemorySubscriber))!;
        
        Assert.Equal(
            typeof(GeneratedInMemorySubscriber),
            registration.GetImplementationType());
        Assert.Equal(
            typeof(IInMemorySubscriber<InMemorySampleMessage, InMemorySamplePayload>),
            registration.GetServiceType());
        Assert.Contains(
            services,
            descriptor =>
                descriptor.ServiceType ==
                typeof(IInMemorySubscriber<InMemorySampleMessage, InMemorySamplePayload>) &&
                descriptor.ImplementationType == typeof(GeneratedInMemorySubscriber));
    }
    
    [Fact]
    public async Task PublishAsyncOnSourceGenerated_ShouldDispatchToEverySubscriberForMessageType()
    {
        var recorder = new DispatchRecorder();
        var services = new ServiceCollection()
            .AddSingleton(recorder);

        services.AddNetPub();

        await using var provider = services.BuildServiceProvider();
        var publisher = provider.GetRequiredService<IPublisher>();
        var message = new MemeMessage(
            "message-id",
            "tests",
            new MemeMessagePayload());

        await publisher.PublishAsync(message);

        Assert.Equal(
            [nameof(MemeSubscriber)],
            recorder.Received);
    }

    private static AzureServiceBusConfiguration BuildConfiguration()
    {
        var services = new ServiceCollection();
        services.AddNetPub(ConnectionString);

        return services
                   .Single(descriptor =>
                       descriptor.ServiceType == typeof(AzureServiceBusConfiguration))
                   .ImplementationInstance as AzureServiceBusConfiguration
               ?? throw new InvalidOperationException(
                   "The Service Bus configuration was not registered.");
    }
}