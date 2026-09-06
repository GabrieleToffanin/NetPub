using Microsoft.CodeAnalysis;

namespace NetPub.SourceGenerators.Diagnostics;

internal static class DiagnosticDescriptors
{
    private const string Category = "NetPub";

    public static readonly DiagnosticDescriptor TypeMustBePartial = new(
        "NETPUB001",
        "Subscriber type must be partial",
        "Type '{0}' must be declared partial to take part in NetPub code generation",
        Category,
        DiagnosticSeverity.Error,
        true);

    public static readonly DiagnosticDescriptor TypeMustNotBeGeneric = new(
        "NETPUB002",
        "Subscriber type must not be generic",
        "Type '{0}' must not be generic to take part in NetPub code generation",
        Category,
        DiagnosticSeverity.Error,
        true);

    public static readonly DiagnosticDescriptor TypeMustNotBeNested = new(
        "NETPUB003",
        "Subscriber type must not be nested",
        "Type '{0}' must not be a nested type to take part in NetPub code generation",
        Category,
        DiagnosticSeverity.Error,
        true);

    public static readonly DiagnosticDescriptor MessageMustDeriveFromMessage = new(
        "NETPUB004",
        "Handled message must derive from Message<TPayload>",
        "Message type '{0}' must derive from NetPub.Contracts.Messaging.Message<TPayload>",
        Category,
        DiagnosticSeverity.Error,
        true);

    public static readonly DiagnosticDescriptor ProviderIsNotSupported = new(
        "NETPUB005",
        "Messaging provider is not supported",
        "Type '{0}' declares a messaging provider that is not supported yet",
        Category,
        DiagnosticSeverity.Error,
        true);

    public static readonly DiagnosticDescriptor SubscriberCountMustBePositive = new(
        "NETPUB006",
        "Subscriber count must be greater than zero",
        "Type '{0}' declares a subscriber count that is not greater than zero",
        Category,
        DiagnosticSeverity.Error,
        true);

    public static readonly DiagnosticDescriptor RetryPolicyIsInvalid = new(
        "NETPUB010",
        "Retry policy is invalid",
        "Type '{0}' declares a retry policy whose attempts are not greater than zero or whose delays are negative or inconsistent",
        Category,
        DiagnosticSeverity.Error,
        true);

    public static readonly DiagnosticDescriptor ConflictingEntityConfiguration = new(
        "NETPUB007",
        "Message cannot use both a queue and a topic",
        "Message type '{0}' is declared with both a queue and a topic",
        Category,
        DiagnosticSeverity.Error,
        true);

    public static readonly DiagnosticDescriptor DuplicateEntityConfiguration = new(
        "NETPUB008",
        "Message must have a single entity configuration",
        "Message type '{0}' is configured by more than one configuration class",
        Category,
        DiagnosticSeverity.Error,
        true);

    public static readonly DiagnosticDescriptor ConfigurationRequiresRemoteProvider = new(
        "NETPUB009",
        "Configuration class requires a remote messaging provider",
        "Type '{0}' configures an entity of the in-memory provider, which has no entities to configure",
        Category,
        DiagnosticSeverity.Error,
        true);

    public static readonly DiagnosticDescriptor ResultRequiresInMemoryProvider = new(
        "NETPUB011",
        "Messages with a result require the in-memory provider",
        "Type '{0}' handles a message returning a result, which only the in-memory provider supports",
        Category,
        DiagnosticSeverity.Error,
        true);

    public static readonly DiagnosticDescriptor DuplicateResultSubscriber = new(
        "NETPUB012",
        "A message with a result must have a single subscriber",
        "Message type '{0}' returns a result, so it must be handled by exactly one subscriber",
        Category,
        DiagnosticSeverity.Error,
        true);
}