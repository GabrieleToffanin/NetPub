using Azure.Messaging.ServiceBus;

namespace NetPub.AzureServiceBus.Subscribing;

internal interface IDispatchableSubscription
{
    ValueTask DispatchAsync(
        IMessageDispatcher dispatcher,
        ServiceBusReceivedMessage message,
        CancellationToken cancellationToken = default);
}
