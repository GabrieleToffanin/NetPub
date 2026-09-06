using System;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NetPub.SourceGenerators.Models;

namespace NetPub.SourceGenerators.Emitting;

/// <summary>
/// The runtime types of one provider the generated code binds to.
/// </summary>
internal sealed class ProviderTypeNames
{
    public static readonly ProviderTypeNames AzureServiceBus = new(
        NetPubTypes.AzureServiceBusSubscribingNamespace,
        NetPubTypes.AzureServiceBusConfigurationNamespace,
        subscriberInterface: "ISubscriber",
        subscriberConfigurationInterface: "ISubscriberConfiguration",
        registrationFactory: "SubscriberRegistrationFactory",
        subscriptionOptionsNamespace: NetPubTypes.AdministrationNamespace,
        subscriptionOptions: "CreateSubscriptionOptions",
        queueConfigurationInterface: "IQueueConfiguration",
        topicConfigurationInterface: "ITopicConfiguration",
        subscriptionConfigurationInterface: "ISubscriptionConfiguration",
        builder: "AzureServiceBusConfigurationBuilder",
        configureMethod: "ConfigureAzureServiceBus");

    public static readonly ProviderTypeNames RabbitMq = new(
        NetPubTypes.RabbitMqSubscribingNamespace,
        NetPubTypes.RabbitMqConfigurationNamespace,
        subscriberInterface: "IRabbitMqSubscriber",
        subscriberConfigurationInterface: "IRabbitMqSubscriberConfiguration",
        registrationFactory: "RabbitMqSubscriberRegistrationFactory",
        subscriptionOptionsNamespace: NetPubTypes.RabbitMqConfigurationNamespace,
        subscriptionOptions: "RabbitMqSubscriptionOptions",
        queueConfigurationInterface: "IRabbitMqQueueConfiguration",
        topicConfigurationInterface: "IRabbitMqTopicConfiguration",
        subscriptionConfigurationInterface: "IRabbitMqSubscriptionConfiguration",
        builder: "RabbitMqConfigurationBuilder",
        configureMethod: "ConfigureRabbitMq");

    public static readonly ProviderTypeNames InMemory = new(
        NetPubTypes.InMemorySubscribingNamespace,
        NetPubTypes.InMemoryConfigurationNamespace,
        subscriberInterface: "IInMemorySubscriber",
        subscriberConfigurationInterface: "IInMemorySubscriberConfiguration",
        registrationFactory: "InMemorySubscriberRegistrationFactory",
        subscriptionOptionsNamespace: null,
        subscriptionOptions: null,
        queueConfigurationInterface: null,
        topicConfigurationInterface: null,
        subscriptionConfigurationInterface: null,
        builder: "InMemoryConfigurationBuilder",
        configureMethod: "ConfigureInMemory");

    private readonly string _subscriberInterface;
    private readonly string _subscriberConfigurationInterface;
    private readonly string _registrationFactory;
    private readonly string? _subscriptionOptionsNamespace;
    private readonly string? _subscriptionOptions;
    private readonly string? _queueConfigurationInterface;
    private readonly string? _topicConfigurationInterface;
    private readonly string? _subscriptionConfigurationInterface;
    private readonly string _builder;

    private ProviderTypeNames(
        string subscribingNamespace,
        string configurationNamespace,
        string subscriberInterface,
        string subscriberConfigurationInterface,
        string registrationFactory,
        string? subscriptionOptionsNamespace,
        string? subscriptionOptions,
        string? queueConfigurationInterface,
        string? topicConfigurationInterface,
        string? subscriptionConfigurationInterface,
        string builder,
        string configureMethod)
    {
        SubscribingNamespace = subscribingNamespace;
        ConfigurationNamespace = configurationNamespace;
        _subscriberInterface = subscriberInterface;
        _subscriberConfigurationInterface = subscriberConfigurationInterface;
        _registrationFactory = registrationFactory;
        _subscriptionOptionsNamespace = subscriptionOptionsNamespace;
        _subscriptionOptions = subscriptionOptions;
        _queueConfigurationInterface = queueConfigurationInterface;
        _topicConfigurationInterface = topicConfigurationInterface;
        _subscriptionConfigurationInterface = subscriptionConfigurationInterface;
        _builder = builder;
        ConfigureMethodName = configureMethod;
    }

    public string SubscribingNamespace { get; }

    public string ConfigurationNamespace { get; }

    /// <summary>
    /// The name of the module method registering this provider's declarations.
    /// </summary>
    public string ConfigureMethodName { get; }

    public static ProviderTypeNames For(ProviderKind provider) =>
        provider switch
        {
            ProviderKind.AzureServiceBus => AzureServiceBus,
            ProviderKind.RabbitMq => RabbitMq,
            ProviderKind.InMemory => InMemory,
            _ => throw new ArgumentOutOfRangeException(nameof(provider), provider, null)
        };

    public NameSyntax SubscriberInterface(TypeSyntax messageType, TypeSyntax payloadType) =>
        SyntaxNames.GenericType(SubscribingNamespace, _subscriberInterface, messageType, payloadType);

    /// <summary>
    /// The subscriber interface carrying the result type of the message.
    /// </summary>
    public NameSyntax SubscriberInterface(
        TypeSyntax messageType,
        TypeSyntax payloadType,
        TypeSyntax resultType) =>
        SyntaxNames.GenericType(
            SubscribingNamespace,
            _subscriberInterface,
            messageType,
            payloadType,
            resultType);

    public NameSyntax SubscriberConfigurationInterface() =>
        SyntaxNames.Type(SubscribingNamespace, _subscriberConfigurationInterface);

    public NameSyntax RegistrationFactory() =>
        SyntaxNames.Type(SubscribingNamespace, _registrationFactory);

    public NameSyntax SubscriptionOptions() =>
        SyntaxNames.Type(
            _subscriptionOptionsNamespace ?? throw NotSupported("subscription options"),
            _subscriptionOptions ?? throw NotSupported("subscription options"));

    public NameSyntax ConfigurationInterface(ConfigurationKind kind) =>
        SyntaxNames.Type(
            ConfigurationNamespace,
            kind switch
            {
                ConfigurationKind.Queue => _queueConfigurationInterface,
                ConfigurationKind.Topic => _topicConfigurationInterface,
                _ => _subscriptionConfigurationInterface
            } ?? throw NotSupported("entity configuration"));

    public NameSyntax Builder() => SyntaxNames.Type(ConfigurationNamespace, _builder);

    private InvalidOperationException NotSupported(string feature) =>
        new($"The provider bound to '{_builder}' does not support {feature}.");
}