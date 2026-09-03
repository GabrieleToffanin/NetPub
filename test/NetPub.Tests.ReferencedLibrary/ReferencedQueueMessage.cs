using NetPub.Contracts.Messaging;

namespace NetPub.Tests.ReferencedLibrary;

public record ReferencedQueueMessage(
    string Id,
    string Source,
    ReferencedQueuePayload Payload)
    : Message<ReferencedQueuePayload>(Id, Source, Payload);

public record ReferencedQueuePayload(string Content);