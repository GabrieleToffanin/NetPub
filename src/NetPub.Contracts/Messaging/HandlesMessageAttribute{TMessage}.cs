namespace NetPub.Contracts.Messaging;

/// <summary>
/// Declares the message handled by a subscriber.
/// </summary>
/// <typeparam name="TMessage">The message type derived from <see cref="Message{T}"/>.</typeparam>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class HandlesMessageAttribute<TMessage> : Attribute
    where TMessage : class, IMessage;
