using Azure.Messaging.ServiceBus.Administration;
using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.Tests.Stubs;

[TopicConfiguration<TopicSampleMessage>]
public sealed partial class TopicSampleMessageTopicConfiguration
{
    public CreateTopicOptions Configure(CreateTopicOptions options)
    {
        options.Name = "generated-sample-topic";
        return options;
    }
}
