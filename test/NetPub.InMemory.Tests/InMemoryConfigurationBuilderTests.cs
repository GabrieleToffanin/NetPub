using NetPub.Contracts.Messaging;
using NetPub.InMemory.Configuration;
using NetPub.InMemory.Subscribing;
using NetPub.InMemory.Tests.Stubs;

namespace NetPub.InMemory.Tests;

public sealed class InMemoryConfigurationBuilderTests
{
    [Fact]
    public void AddSubscriber_ShouldRegisterTheRequestServiceType()
    {
        var configuration = Build(builder => builder.AddSubscriber<GetOrderSummarySubscriber>());

        var registration = Assert.Single(configuration.SubscriberConfigurations);
        Assert.Equal(typeof(GetOrderSummaryMessage), registration.GetMessageType());
        Assert.Equal(typeof(GetOrderSummarySubscriber), registration.GetImplementationType());
        Assert.Equal(
            typeof(IInMemorySubscriber<GetOrderSummaryMessage, OrderQuery, OrderSummary>),
            registration.GetServiceType());
        Assert.True(configuration.HasRequestFor(typeof(GetOrderSummaryMessage)));
        Assert.True(configuration.HasSubscribersFor(typeof(GetOrderSummaryMessage)));
    }

    [Fact]
    public void AddSubscriber_ShouldNotTreatAPlainSubscriberAsARequest()
    {
        var configuration = Build(builder =>
            builder.AddSubscriber<GeneratedRetryingInMemorySubscriber>());

        Assert.False(configuration.HasRequestFor(typeof(RetryingSampleMessage)));
        Assert.True(configuration.HasSubscribersFor(typeof(RetryingSampleMessage)));
    }

    [Fact]
    public void AddSubscriber_ShouldCaptureTheRetryPolicyOfARequestSubscriber()
    {
        var configuration = Build(builder => builder.AddSubscriber<RetryingRequestSubscriber>());

        var policy = configuration.RetryPoliciesBySubscriberType[typeof(RetryingRequestSubscriber)];
        Assert.Equal(3, policy.MaxAttempts);
        Assert.Equal(TimeSpan.FromMilliseconds(1), policy.InitialDelay);
        Assert.Equal(TimeSpan.FromMilliseconds(5), policy.MaxDelay);
    }

    /// <summary>
    /// The generator reports NETPUB012 for duplicates it can see, but a duplicate can still come
    /// from a referenced assembly, so the builder has to refuse it too.
    /// </summary>
    [Fact]
    public void AddSubscriber_ShouldRejectASecondSubscriberOfAMessageWithAResult()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => Build(builder =>
        {
            builder.AddSubscriber<HandwrittenRequestSubscriber>();
            builder.AddSubscriber<OtherHandwrittenRequestSubscriber>();
        }));

        Assert.Contains("exactly one subscriber", exception.Message);
        Assert.Contains(typeof(HandwrittenRequestMessage).FullName!, exception.Message);
    }

    [Fact]
    public void AddSubscriber_ShouldRejectTheSameSubscriberTwice()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => Build(builder =>
        {
            builder.AddSubscriber<GetOrderSummarySubscriber>();
            builder.AddSubscriber<GetOrderSummarySubscriber>();
        }));

        Assert.Contains("is already registered", exception.Message);
    }

    [Fact]
    public void AddSubscriber_WithExplicitTypeArguments_ShouldRegisterTheRequestSubscriber()
    {
        var configuration = Build(builder =>
            builder.AddSubscriber<
                HandwrittenRequestMessage,
                OrderQuery,
                string,
                HandwrittenRequestSubscriber>());

        Assert.True(configuration.HasRequestFor(typeof(HandwrittenRequestMessage)));
    }

    private static InMemoryConfiguration Build(Action<InMemoryConfigurationBuilder> configure)
    {
        var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
        services.AddInMemory(configure);

        return services
                   .Single(descriptor => descriptor.ServiceType == typeof(InMemoryConfiguration))
                   .ImplementationInstance as InMemoryConfiguration
               ?? throw new InvalidOperationException("The in-memory configuration was not registered.");
    }

    public record HandwrittenRequestMessage(string Id, string Source, OrderQuery Payload)
        : Message<OrderQuery, string>(Id, Source, Payload);

    // Written by hand on purpose: the generator would refuse to emit two subscribers for the same
    // message with a result.
    public sealed class HandwrittenRequestSubscriber
        : IInMemorySubscriber<HandwrittenRequestMessage, OrderQuery, string>
    {
        public ValueTask<string> HandleAsync(
            HandwrittenRequestMessage message,
            CancellationToken cancellationToken = default) =>
            ValueTask.FromResult("first");
    }

    public sealed class OtherHandwrittenRequestSubscriber
        : IInMemorySubscriber<HandwrittenRequestMessage, OrderQuery, string>
    {
        public ValueTask<string> HandleAsync(
            HandwrittenRequestMessage message,
            CancellationToken cancellationToken = default) =>
            ValueTask.FromResult("second");
    }
}
