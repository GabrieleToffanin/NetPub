using NetPub.Contracts.Messaging;

namespace NetPub.Tests.ReferencedLibrary;

public record ReferencedInMemoryMessage(
    string Id,
    string Source,
    ReferencedInMemoryPayload Payload)
    : Message<ReferencedInMemoryPayload>(Id, Source, Payload);

public record ReferencedInMemoryPayload;