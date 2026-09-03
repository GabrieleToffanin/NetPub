namespace NetPub.SourceGenerators.Models;

/// <summary>
/// A generated module the aggregated <c>AddNetPub</c> delegates to: either the module of the
/// current assembly or one advertised by a referenced assembly through
/// <c>[assembly: NetPubModule]</c>.
/// </summary>
internal sealed record ModuleReference(
    string FullyQualifiedTypeName,
    ProviderSet Providers);