namespace NetPub.SourceGenerators.Models;

internal sealed record GenerationResult<TModel>(
    TModel? Model,
    DiagnosticInfo? Diagnostic)
    where TModel : class
{
    public static GenerationResult<TModel> FromModel(TModel model) =>
        new(model, null);

    public static GenerationResult<TModel> FromDiagnostic(DiagnosticInfo diagnostic) =>
        new(null, diagnostic);
}
