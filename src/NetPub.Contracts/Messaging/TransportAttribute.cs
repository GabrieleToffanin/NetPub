namespace NetPub.Contracts.Messaging;

/// <summary>
/// Declares the transport used by a subscriber.
/// </summary>
/// <param name="transport">The transport the subscriber consumes from.</param>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class TransportAttribute(Transport transport) : Attribute
{
    public Transport Transport { get; } = transport;
}
