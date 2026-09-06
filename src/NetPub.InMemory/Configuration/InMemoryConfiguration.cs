using System.Collections.ObjectModel;
using NetPub.Contracts.Resilience;
using NetPub.InMemory.Subscribing;

namespace NetPub.InMemory.Configuration;

/// <summary>
/// The immutable set of in-memory subscribers produced by <see cref="InMemoryConfigurationBuilder"/>.
/// </summary>
public sealed record InMemoryConfiguration
{
    public IReadOnlyList<IInMemorySubscriberConfiguration> SubscriberConfigurations { get; init; } = [];

    /// <summary>
    /// Retry policies keyed by subscriber implementation type; subscribers without an entry fail fast.
    /// </summary>
    public IReadOnlyDictionary<Type, RetryPolicy> RetryPoliciesBySubscriberType { get; init; } =
        ReadOnlyDictionary<Type, RetryPolicy>.Empty;

    /// <summary>
    /// One dispatchable registration per message type; every subscriber of a message shares it.
    /// </summary>
    internal IReadOnlyDictionary<Type, IDispatchableInMemorySubscription> SubscriptionsByMessageType
    {
        get;
        init;
    } = ReadOnlyDictionary<Type, IDispatchableInMemorySubscription>.Empty;

    /// <summary>
    /// The single request/response registration of every message type declaring a result.
    /// </summary>
    internal IReadOnlyDictionary<Type, IDispatchableInMemoryRequest> RequestsByMessageType
    {
        get;
        init;
    } = ReadOnlyDictionary<Type, IDispatchableInMemoryRequest>.Empty;

    public bool HasSubscribersFor(Type messageType) =>
        SubscriptionsByMessageType.ContainsKey(messageType);

    /// <summary>
    /// Whether the message type is handled by a subscriber returning a result.
    /// </summary>
    public bool HasRequestFor(Type messageType) => RequestsByMessageType.ContainsKey(messageType);
}