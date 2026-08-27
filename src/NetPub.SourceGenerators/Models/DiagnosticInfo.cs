using Microsoft.CodeAnalysis;

namespace NetPub.SourceGenerators.Models;

internal sealed record DiagnosticInfo(
    DiagnosticDescriptor Descriptor,
    LocationInfo? Location,
    string MessageArgument)
{
    public Diagnostic ToDiagnostic() =>
        Diagnostic.Create(Descriptor, Location?.ToLocation(), MessageArgument);
}
