namespace NetPub.SourceGenerators.Models;

internal sealed record ConfigurationModel(
    DeclarationInfo Declaration,
    ConfigurationKind Kind,
    string? TargetType);
