namespace NetPub.SourceGenerators.Models;

/// <summary>
/// Everything one assembly registers against a single provider.
/// </summary>
internal sealed record RegistrationModel(
    ProviderKind Provider,
    EquatableArray<EntityRegistration> Entities,
    EquatableArray<SubscriberRegistration> Subscribers,
    EquatableArray<SubscriptionRegistration> Subscriptions)
{
    public bool IsEmpty => Entities.Count == 0 && Subscribers.Count == 0;
}