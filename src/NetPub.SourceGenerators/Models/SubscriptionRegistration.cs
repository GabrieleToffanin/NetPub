namespace NetPub.SourceGenerators.Models;

internal sealed record SubscriptionRegistration(
    string SubscriberType,
    string ConfigurationType,
    ProviderKind Provider);