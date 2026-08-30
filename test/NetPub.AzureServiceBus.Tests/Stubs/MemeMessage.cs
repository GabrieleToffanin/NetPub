using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.IntegrationTests.Messaging;

public record MemeMessage(string Id, string Source, MemeMessagePayload Payload) : Message<MemeMessagePayload>(Id, Source, Payload)
{
}

public class MemeMessagePayload
{
}