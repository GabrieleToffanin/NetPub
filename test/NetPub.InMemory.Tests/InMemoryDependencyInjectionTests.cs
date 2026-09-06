using Microsoft.Extensions.DependencyInjection;
using NetPub.InMemory.Configuration;
using NetPub.InMemory.Publishing;
using NetPub.InMemory.Subscribing;
using NetPub.InMemory.Tests.Stubs;
using NetPub.Publishing;

namespace NetPub.InMemory.Tests;

public sealed class InMemoryDependencyInjectionTests
{
    [Fact]
    public void AddInMemory_ShouldRegisterBothProvidersAndTheirEntryPoints()
    {
        var services = new ServiceCollection();

        services.AddInMemory();

        Assert.Single(services, static descriptor => descriptor.ServiceType == typeof(IPublisher));
        Assert.Single(services, static descriptor => descriptor.ServiceType == typeof(ISender));
        Assert.Contains(
            services,
            static descriptor =>
                descriptor.ServiceType == typeof(IPublishingProvider) &&
                descriptor.ImplementationType == typeof(InMemoryPublishingProvider));
        Assert.Contains(
            services,
            static descriptor =>
                descriptor.ServiceType == typeof(ISendingProvider) &&
                descriptor.ImplementationType == typeof(InMemorySendingProvider));
    }

    [Fact]
    public void AddInMemory_ShouldRegisterRequestSubscribersAsScopedAgainstTheirTypedInterface()
    {
        var services = new ServiceCollection();

        services.AddInMemory(static builder => builder.AddSubscriber<GetOrderSummarySubscriber>());

        var descriptor = Assert.Single(
            services,
            static registered => registered.ImplementationType == typeof(GetOrderSummarySubscriber));
        Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
        Assert.Equal(
            typeof(IInMemorySubscriber<GetOrderSummaryMessage, OrderQuery, OrderSummary>),
            descriptor.ServiceType);
    }

    [Fact]
    public void AddInMemory_ShouldNotRegisterTheSameProviderTwice()
    {
        var services = new ServiceCollection();

        services.AddInMemory();
        services.AddInMemory();

        Assert.Single(services, static descriptor => descriptor.ServiceType == typeof(ISendingProvider));
        Assert.Single(services, static descriptor => descriptor.ServiceType == typeof(IPublishingProvider));
    }

    [Fact]
    public void AddInMemory_ShouldRejectANullConfigureCallback()
    {
        var services = new ServiceCollection();

        Assert.Throws<ArgumentNullException>(() => services.AddInMemory(null!));
    }

    [Fact]
    public void AddNetPub_ShouldRegisterEveryGeneratedRequestSubscriber()
    {
        var services = new ServiceCollection();

        services.AddNetPub();

        var configuration = services
                                .Single(descriptor =>
                                    descriptor.ServiceType == typeof(InMemoryConfiguration))
                                .ImplementationInstance as InMemoryConfiguration
                            ?? throw new InvalidOperationException(
                                "The in-memory configuration was not registered.");

        Assert.True(configuration.HasRequestFor(typeof(GetOrderSummaryMessage)));
        Assert.True(configuration.HasRequestFor(typeof(CountItemsMessage)));
        Assert.True(configuration.HasRequestFor(typeof(RetryingRequestMessage)));
        Assert.False(configuration.HasRequestFor(typeof(RetryingSampleMessage)));
    }
}
