using NetPub.AzureServiceBus.IntegrationTests.Messaging;
using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.Tests.Stubs;

[HandlesMessage<MemeMessage>]
[Transport(Transport.Memory)]
public sealed partial class MemeSubscriber(DispatchRecorder recorder)
{
    public ValueTask HandleAsync(MemeMessage message, CancellationToken cancellationToken = default)
    {
        recorder.Record(nameof(MemeSubscriber));
        return ValueTask.CompletedTask;
    }
}