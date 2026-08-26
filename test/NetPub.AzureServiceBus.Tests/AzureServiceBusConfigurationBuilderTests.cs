using Microsoft.Extensions.DependencyInjection;
using NetPub.AzureServiceBus.Configuration;
using NetPub.AzureServiceBus.Subscribing;
using NetPub.AzureServiceBus.Tests.Stubs;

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
    public void AddSubscriber_ShouldRejectDuplicateSubscriber()
    {
        var builder = new AzureServiceBusConfigurationBuilder();
        builder.AddSubscriber<SampleMessage, SamplePayload, SampleSubscriber>();

        var exception = Assert.Throws<InvalidOperationException>(
            () => builder.AddSubscriber<SampleMessage, SamplePayload, SampleSubscriber>());

        Assert.Contains("already registered", exception.Message);
    }

    [Fact]
    public void AddSubscriber_ShouldAllowDifferentSubscribersForSameMessageType()
    {
        var services = new ServiceCollection();

        services.AddAzureServiceBus(
            ConnectionString,
            builder =>
            {
                builder.AddQueue<SampleMessage, SamplePayload>(_ => { });
                builder.AddSubscriber<SampleMessage, SamplePayload, SampleSubscriber>();
                builder.AddSubscriber<SampleMessage, SamplePayload, AlternateSubscriber>();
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
    public void AddAzureServiceBus_ShouldRejectSubscriberWithoutQueue()
    {
        var services = new ServiceCollection();

        var exception = Assert.Throws<InvalidOperationException>(
            () => services.AddAzureServiceBus(
                ConnectionString,
                builder => builder.AddSubscriber<SampleMessage, SamplePayload, SampleSubscriber>()));

        Assert.Contains("No queue is configured", exception.Message);
    }

    [Fact]
    public void AddQueue_ShouldRejectNullConfiguration()
    {
        var builder = new AzureServiceBusConfigurationBuilder();

        Assert.Throws<ArgumentNullException>(
            () => builder.AddQueue<SampleMessage, SamplePayload>(null!));
    }

    private static AzureServiceBusConfiguration GetConfiguration(IServiceCollection services) =>
        services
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
