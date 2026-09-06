namespace NetPub.SourceGenerators.Models;

internal sealed record SubscriberModel(
    DeclarationInfo Declaration,
    string MessageType,
    string PayloadType,
    TransportKind Transport,
    ProviderKind Provider,
    int SubscriberCount,
    RetryPolicyModel? Retry,
    string? ResultType = null);