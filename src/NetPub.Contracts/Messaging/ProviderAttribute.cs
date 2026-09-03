namespace NetPub.Contracts.Messaging;

/// <summary>
/// Declares the messaging platform serving a subscriber, a message or a configuration class.
/// </summary>
/// <remarks>
/// Subscribers and configuration classes without this attribute inherit the provider declared
/// on their message type, and fall back to <see cref="MessagingProvider.AzureServiceBus"/>.
/// </remarks>
/// <param name="provider">The messaging platform the annotated type is generated for.</param>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class ProviderAttribute(MessagingProvider provider) : Attribute
{
    public MessagingProvider Provider { get; } = provider;
}
