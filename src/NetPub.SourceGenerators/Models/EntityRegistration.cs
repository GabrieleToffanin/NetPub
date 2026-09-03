namespace NetPub.SourceGenerators.Models;

internal sealed record EntityRegistration(
    string MessageType,
    TransportKind Transport,
    ProviderKind Provider,
    string? ConfigurationType,
    EntitySource Source,
    LocationInfo? Location);