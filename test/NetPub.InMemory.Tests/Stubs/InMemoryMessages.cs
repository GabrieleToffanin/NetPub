using NetPub.Contracts.Messaging;

namespace NetPub.InMemory.Tests.Stubs;

public record InMemorySampleMessage(
    string Id,
    string Source,
    InMemorySamplePayload Payload)
    : Message<InMemorySamplePayload>(Id, Source, Payload);

public record InMemorySamplePayload;

/// <summary>
/// A request: its subscriber answers with an <see cref="OrderSummary"/>.
/// </summary>
public record GetOrderSummaryMessage(
    string Id,
    string Source,
    OrderQuery Payload)
    : Message<OrderQuery, OrderSummary>(Id, Source, Payload);

public record OrderQuery(string OrderNumber);

public sealed record OrderSummary(string OrderNumber, decimal Total);

/// <summary>
/// A request whose result is a value type, to prove the dispatch bridge does not box.
/// </summary>
public record CountItemsMessage(
    string Id,
    string Source,
    OrderQuery Payload)
    : Message<OrderQuery, int>(Id, Source, Payload);

/// <summary>
/// A request whose subscriber fails until the retry policy lets it through.
/// </summary>
public record RetryingRequestMessage(
    string Id,
    string Source,
    RetryingRequestPayload Payload)
    : Message<RetryingRequestPayload, string>(Id, Source, Payload);

public record RetryingRequestPayload(int FailuresBeforeSuccess);

/// <summary>
/// A request whose subscriber blocks until it is cancelled.
/// </summary>
public record CancellableRequestMessage(
    string Id,
    string Source,
    OrderQuery Payload)
    : Message<OrderQuery, string>(Id, Source, Payload);
