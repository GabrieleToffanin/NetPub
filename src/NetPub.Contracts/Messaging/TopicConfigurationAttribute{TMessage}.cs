namespace NetPub.Contracts.Messaging;

/// <summary>
/// Declares a class that configures the topic backing a message.
/// </summary>
/// <typeparam name="TMessage">The message published to the configured topic.</typeparam>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class TopicConfigurationAttribute<TMessage> : Attribute
    where TMessage : class, IMessage;
