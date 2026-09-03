using Azure.Messaging.ServiceBus.Administration;
using NetPub.Contracts.Messaging;

namespace NetPub.Tests.ReferencedLibrary;

[QueueConfiguration<ReferencedQueueMessage>]
public sealed partial class ReferencedQueueConfiguration
{
    public const string QueueName = "referenced-queue";

    public CreateQueueOptions Configure(CreateQueueOptions options)
    {
        options.Name = QueueName;
        return options;
    }
}