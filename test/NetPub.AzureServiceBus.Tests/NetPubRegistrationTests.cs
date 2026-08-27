using Microsoft.Extensions.DependencyInjection;
using NetPub.AzureServiceBus.Configuration;
using NetPub.AzureServiceBus.Subscribing;
using NetPub.AzureServiceBus.Tests.Stubs;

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
