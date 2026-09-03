using NetPub.Contracts.Messaging;
using NetPub.RabbitMq.Configuration;

namespace NetPub.RabbitMq.IntegrationTests.Messaging;

[TopicConfiguration<CustomerRegisteredMessage>]
[Provider(MessagingProvider.RabbitMq)]
public sealed partial class CustomerRegisteredTopicConfiguration
{
    public const string TopicName = "netpub-customers";

    public RabbitMqTopicOptions Configure(RabbitMqTopicOptions options)
    {
        options.Name = TopicName;

        return options;
    }
}