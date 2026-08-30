namespace NetPub.Contracts.Messaging;

/// <summary>
/// Represents the messaging entity a subscriber consumes from.
/// </summary>
public enum Transport
{
    Queue,
    Topic,
    Memory
}
