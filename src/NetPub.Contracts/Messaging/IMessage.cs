namespace NetPub.Contracts.Messaging;

public interface IMessage
{
    /// <summary>
    /// The correlation identifier of the message; carried as the transport message id.
    /// </summary>
    string Id { get; }

    /// <summary>
    /// The service that produced the message.
    /// </summary>
    string Source { get; }

    static abstract Type GetPayloadType();
}
