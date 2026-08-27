using Azure.Messaging.ServiceBus.Administration;
using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.IntegrationTests.Messaging;

[TopicConfiguration<CustomerRegisteredMessage>]
public sealed partial class CustomerRegisteredTopicConfiguration
{
    public const string TopicName = "netpub-customers";

    public CreateTopicOptions Configure(CreateTopicOptions options)
    {
        options.Name = TopicName;
        options.SupportOrdering = true;

        return options;
    }
}
