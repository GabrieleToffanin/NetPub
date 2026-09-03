using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using NetPub.AzureServiceBus.Configuration;
using NetPub.AzureServiceBus.Tests.Stubs;
using NetPub.Contracts.Messaging;
using NetPub.InMemory.Configuration;
using NetPub.Publishing;
using NetPub.Tests.ReferencedLibrary;

namespace NetPub.AzureServiceBus.Tests;

/// <summary>
/// Proves that the generated <c>AddNetPub</c> of this assembly also registers the declarations of
/// the referenced <c>NetPub.Tests.ReferencedLibrary</c> through its generated module.
/// </summary>
public sealed class NetPubAggregationTests
{
    private const string ConnectionString =
        "Endpoint=sb://test.servicebus.windows.net/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=your_shared_access_key";

    [Fact]
    public void ReferencedLibrary_ShouldAdvertiseItsGeneratedModule()
    {
        var attribute = typeof(ReferencedQueueSubscriber).Assembly
            .GetCustomAttribute<NetPubModuleAttribute>();

        Assert.NotNull(attribute);
        Assert.Equal("NetPub.Generated.NetPubTestsReferencedLibraryNetPubModule", attribute.ModuleType.FullName);
        Assert.NotNull(attribute.ModuleType.GetMethod("ConfigureAzureServiceBus"));
        Assert.NotNull(attribute.ModuleType.GetMethod("ConfigureInMemory"));
        Assert.Null(attribute.ModuleType.GetMethod("ConfigureRabbitMq"));
    }

    [Fact]
    public void AddNetPub_ShouldRegisterAzureSubscribersOfReferencedAssembly()
    {
        var services = new ServiceCollection();

        services.AddNetPub(ConnectionString);

        var configuration = GetConfiguration<AzureServiceBusConfiguration>(services);
        Assert.Equal(
            ReferencedQueueConfiguration.QueueName,
            configuration.QueueNamesByMessageType[typeof(ReferencedQueueMessage)]);
        Assert.Contains(
            configuration.SubscriberConfigurations,
            registration => registration.GetImplementationType() == typeof(ReferencedQueueSubscriber));
        Assert.Contains(
            configuration.SubscriberConfigurations,
            registration => registration.GetImplementationType() == typeof(GeneratedQueueSubscriber));
    }

    [Fact]
    public async Task AddNetPub_ShouldDispatchInMemoryMessagesToReferencedSubscribers()
    {
        var recorder = new ReferencedMessageRecorder();
        var services = new ServiceCollection().AddSingleton(recorder);
        services.AddNetPub();

        var configuration = GetConfiguration<InMemoryConfiguration>(services);
        Assert.Contains(
            configuration.SubscriberConfigurations,
            registration => registration.GetImplementationType() == typeof(ReferencedInMemorySubscriber));

        await using var provider = services.BuildServiceProvider();
        await provider.GetRequiredService<IPublisher>().PublishAsync(
            new ReferencedInMemoryMessage("referenced-id", "tests", new ReferencedInMemoryPayload()));

        Assert.Equal(["referenced-id"], recorder.Received);
    }

    [Fact]
    public void AddNetPub_WithBuilder_ShouldRegisterEveryProvider()
    {
        var services = new ServiceCollection();

        services.AddNetPub(netPub => netPub.UseAzureServiceBus(ConnectionString));

        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(AzureServiceBusConfiguration));
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(InMemoryConfiguration));
        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IPublisher));
    }

    [Fact]
    public void AddNetPub_WithBuilder_ShouldRejectMissingRemoteProvider()
    {
        var services = new ServiceCollection();

        var exception = Assert.Throws<InvalidOperationException>(
            () => services.AddNetPub(static _ => { }));

        Assert.Contains("UseAzureServiceBus", exception.Message);
    }

    private static TConfiguration GetConfiguration<TConfiguration>(IServiceCollection services)
        where TConfiguration : class =>
        services
            .Single(descriptor => descriptor.ServiceType == typeof(TConfiguration))
            .ImplementationInstance as TConfiguration
        ?? throw new InvalidOperationException($"{typeof(TConfiguration).Name} was not registered.");
}