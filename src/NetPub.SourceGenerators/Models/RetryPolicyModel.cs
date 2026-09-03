namespace NetPub.SourceGenerators.Models;

internal sealed record RetryPolicyModel(
    int MaxAttempts,
    int InitialDelayMilliseconds,
    int MaxDelayMilliseconds);