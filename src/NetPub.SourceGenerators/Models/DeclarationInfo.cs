namespace NetPub.SourceGenerators.Models;

internal sealed record DeclarationInfo(
    string? Namespace,
    string TypeName,
    DeclarationKind Kind,
    bool IsPublic)
{
    public string GetHintName() =>
        Namespace is null
            ? TypeName + ".g.cs"
            : Namespace + "." + TypeName + ".g.cs";

    public string GetFullyQualifiedName() =>
        Namespace is null
            ? "global::" + TypeName
            : "global::" + Namespace + "." + TypeName;
}
