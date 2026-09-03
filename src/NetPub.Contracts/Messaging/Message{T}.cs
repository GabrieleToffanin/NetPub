namespace NetPub.Contracts.Messaging;

/// <summary>
/// Represents an AMQP message with a generic payload.
/// </summary>
/// <param name="Id">Must be the correlation ID of the message.</param>
/// <param name="Source">The outbound service producing the message.</param>
/// <param name="Payload">Any payload, serialized as JSON when the message crosses a transport.</param>
/// <typeparam name="T">The payload type, so the message can be deserialized when subscribed to.</typeparam>
public record Message<T>(
    string Id,
    string Source,
    T Payload) : IMessage
{
    public static Type GetPayloadType() => typeof(T);
}