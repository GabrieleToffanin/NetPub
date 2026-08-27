namespace NetPub.Contracts.Messaging;

/// <summary>
/// Declares a class that configures the queue backing a message.
/// </summary>
/// <typeparam name="TMessage">The message stored in the configured queue.</typeparam>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class QueueConfigurationAttribute<TMessage> : Attribute
    where TMessage : class, IMessage;
