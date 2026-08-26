namespace NetPub.Contracts.Messaging;

/// <summary>
/// Represents an AMQP message with a string payload.
/// </summary>
/// <param name="Id">Must be the correlation ID of the message.</param>
/// <param name="Source">The outbound service producing the message.</param>
/// <param name="Type">The type of the message.</param>
/// <param name="Content">The content of the message.</param>
public record Message(
    string Id,
    string Source,
    string Type,
    string Content);