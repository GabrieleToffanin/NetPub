namespace NetPub.SourceGenerators.Models;

internal sealed record SubscriberRegistration(
    string SubscriberType,
    string MessageType,
    TransportKind Transport,
    ProviderKind Provider,
    bool HasResult = false,
    LocationInfo? Location = null);
