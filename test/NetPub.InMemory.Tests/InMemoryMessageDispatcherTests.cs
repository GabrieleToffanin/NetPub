using Microsoft.Extensions.DependencyInjection;
using NetPub.Contracts.Messaging;
using NetPub.InMemory.Configuration;
using NetPub.InMemory.Subscribing;
using NetPub.InMemory.Tests.Stubs;
using NetPub.Publishing;

namespace NetPub.InMemory.Tests;

public sealed class InMemoryMessageDispatcherTests
{
    [Fact]
    public async Task DispatchAsync_ShouldResolveTheRequestSubscriberInANewScopeEveryTime()
    {
        var services = new ServiceCollection().AddScoped<ScopedDependency>();
        services.AddInMemory(static builder => builder.AddSubscriber<ScopedRequestSubscriber>());

        await using var provider = services.BuildServiceProvider();
        var sender = provider.GetRequiredService<ISender>();

        var first = await sender.SendAsync(new ScopedRequestMessage("first", "tests", new OrderQuery("a")));
        var second = await sender.SendAsync(new ScopedRequestMessage("second", "tests", new OrderQuery("b")));

        Assert.NotEqual(first, second);
    }

    [Fact]
    public async Task DispatchAsync_ShouldRejectAMessageWithoutRegisteredSubscriber()
    {
        var services = new ServiceCollection();
        services.AddInMemory();

        await using var provider = services.BuildServiceProvider();
        var dispatcher = provider.GetRequiredService<IInMemoryMessageDispatcher>();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => dispatcher
                .DispatchAsync<ScopedRequestMessage, OrderQuery, Guid>(
                    new ScopedRequestMessage("id", "tests", new OrderQuery("a")))
                .AsTask());

        Assert.Contains("No subscriber is registered", exception.Message);
    }

    [Fact]
    public async Task DispatchAsync_ShouldRejectANullMessage()
    {
        var services = new ServiceCollection();
        services.AddInMemory(static builder => builder.AddSubscriber<ScopedRequestSubscriber>());

        await using var provider = services.BuildServiceProvider();
        var dispatcher = provider.GetRequiredService<IInMemoryMessageDispatcher>();

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => dispatcher
                .DispatchAsync<ScopedRequestMessage, OrderQuery, Guid>(null!)
                .AsTask());
    }

    [Fact]
    public async Task DispatchAsync_ShouldRejectAMessageOfTheWrongType()
    {
        var services = new ServiceCollection();
        services.AddInMemory(static builder => builder.AddSubscriber<ScopedRequestSubscriber>());

        await using var provider = services.BuildServiceProvider();
        var configuration = provider.GetRequiredService<InMemoryConfiguration>();
        var registration = (IDispatchableInMemoryRequest<Guid>)configuration
            .SubscriberConfigurations
            .Single();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => registration
                .DispatchAsync(
                    provider.GetRequiredService<IInMemoryMessageDispatcher>(),
                    new InMemorySampleMessage("id", "tests", new InMemorySamplePayload()))
                .AsTask());

        Assert.Contains("cannot be dispatched as", exception.Message);
    }

    public record ScopedRequestMessage(string Id, string Source, OrderQuery Payload)
        : Message<OrderQuery, Guid>(Id, Source, Payload);

    public sealed class ScopedDependency
    {
        public Guid Id { get; } = Guid.NewGuid();
    }

    public sealed class ScopedRequestSubscriber(ScopedDependency dependency)
        : IInMemorySubscriber<ScopedRequestMessage, OrderQuery, Guid>
    {
        public ValueTask<Guid> HandleAsync(
            ScopedRequestMessage message,
            CancellationToken cancellationToken = default) =>
            ValueTask.FromResult(dependency.Id);
    }
}
