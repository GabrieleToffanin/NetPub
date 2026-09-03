using NetPub.Contracts.Messaging;

namespace NetPub.Tests.ReferencedLibrary;

/// <summary>
/// An Azure Service Bus queue subscriber declared outside the host assembly.
/// </summary>
[HandlesMessage<ReferencedQueueMessage>]
public sealed partial class ReferencedQueueSubscriber
{
    public ValueTask HandleAsync(
        ReferencedQueueMessage message,
        CancellationToken cancellationToken = default) =>
        ValueTask.CompletedTask;
}