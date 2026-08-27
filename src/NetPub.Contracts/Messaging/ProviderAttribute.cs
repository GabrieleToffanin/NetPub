namespace NetPub.Contracts.Messaging;

/// <summary>
/// Declares the messaging platform serving a subscriber.
/// </summary>
/// <param name="provider">The messaging platform the subscriber is generated for.</param>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class ProviderAttribute(MessagingProvider provider) : Attribute
{
    public MessagingProvider Provider { get; } = provider;
}
