using NetPub.InMemory.Subscribing;

namespace NetPub.InMemory.Configuration;

public sealed record InMemoryConfiguration
{
    public IList<IInMemorySubscriberConfiguration> SubscriberConfigurations { get; internal set; } =
        Array.Empty<IInMemorySubscriberConfiguration>();
}
