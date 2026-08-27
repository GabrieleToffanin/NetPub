namespace NetPub.Contracts.Messaging;

/// <summary>
/// Declares a class that configures the topic subscription of a subscriber.
/// </summary>
/// <typeparam name="TSubscriber">The subscriber owning the configured subscription.</typeparam>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class SubscriberConfigurationAttribute<TSubscriber> : Attribute
    where TSubscriber : class;
