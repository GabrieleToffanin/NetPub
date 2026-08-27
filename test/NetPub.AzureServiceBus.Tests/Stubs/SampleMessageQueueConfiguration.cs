using Azure.Messaging.ServiceBus.Administration;
using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.Tests.Stubs;

[QueueConfiguration<SampleMessage>]
public sealed partial class SampleMessageQueueConfiguration
{
    public CreateQueueOptions Configure(CreateQueueOptions options)
    {
        options.Name = "generated-sample-queue";
        return options;
    }
}
