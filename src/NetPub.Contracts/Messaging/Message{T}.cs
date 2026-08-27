namespace NetPub.Contracts.Messaging;

/// <summary>
/// Represents an AMQP message with a generic payload.
/// </summary>
/// <param name="Id">Must be the correlation ID of the message.</param>
/// <param name="Source">The outbound service producing the message.</param>
/// <param name="Payload">Any paylod, it will be deserialized using <see cref="JsonSerialize"/></param>
/// <typeparam name="T">The type of the message so it can be properly deserialized when subscribed to.</typeparam>
public record Message<T>(
    string Id,
    string Source,
    T Payload) : IMessage
{
    public static Type GetPayloadType() => typeof(T);
}