namespace NetPub.SourceGenerators.Models;

internal sealed record EntityRegistration(
    string MessageType,
    TransportKind Transport,
    string? ConfigurationType,
    EntitySource Source,
    LocationInfo? Location);
