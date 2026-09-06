namespace NetPub.Contracts.Messaging;

/// <summary>
/// Represents a message with a generic payload whose subscriber returns a result.
/// </summary>
/// <param name="Id">Must be the correlation ID of the message.</param>
/// <param name="Source">The outbound service producing the message.</param>
/// <param name="Payload">Any payload, serialized as JSON when the message crosses a transport.</param>
/// <typeparam name="T">The payload type, so the message can be deserialized when subscribed to.</typeparam>
/// <typeparam name="TResult">The result produced by the subscriber of the message.</typeparam>
/// <remarks>
/// Only the in-memory provider can carry a result back to the caller, so exactly one subscriber may
/// handle a message deriving from this record.
/// </remarks>
public record Message<T, TResult>(
    string Id,
    string Source,
    T Payload) : Message<T>(Id, Source, Payload), IMessage<TResult>;
