using NetPub.Contracts.Messaging;

namespace NetPub.Tests.ReferencedLibrary;

/// <summary>
/// An in-memory subscriber declared outside the host assembly.
/// </summary>
[HandlesMessage<ReferencedInMemoryMessage>]
[Provider(MessagingProvider.InMemory)]
public sealed partial class ReferencedInMemorySubscriber(ReferencedMessageRecorder recorder)
{
    public ValueTask HandleAsync(
        ReferencedInMemoryMessage message,
        CancellationToken cancellationToken = default)
    {
        recorder.Record(message.Id);
        return ValueTask.CompletedTask;
    }
}