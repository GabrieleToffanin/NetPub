namespace NetPub.SourceGenerators.Models;

internal sealed record RegistrationModel(
    EquatableArray<EntityRegistration> Entities,
    EquatableArray<SubscriberRegistration> Subscribers,
    EquatableArray<SubscriptionRegistration> Subscriptions);
