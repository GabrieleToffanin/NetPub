namespace NetPub.Contracts.Messaging;

/// <summary>
/// Declares how many messages a subscriber processes concurrently.
/// </summary>
/// <param name="subscriberCount">The number of concurrent subscriber instances.</param>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class SubscriberCountAttribute(int subscriberCount) : Attribute
{
    public int SubscriberCount { get; } = subscriberCount;
}
