using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace NetPub.SourceGenerators.Tests.Infrastructure;

/// <summary>
/// The result of one generator run: what was reported, what was emitted and whether the emitted
/// source actually compiles together with the input.
/// </summary>
internal sealed class GeneratorOutput(
    ImmutableArray<Diagnostic> diagnostics,
    Compilation outputCompilation,
    GeneratorDriverRunResult runResult)
{
    public ImmutableArray<Diagnostic> Diagnostics => diagnostics;

    public IEnumerable<string> DiagnosticIds => diagnostics.Select(static diagnostic => diagnostic.Id);

    public IReadOnlyList<string> HintNames =>
        runResult.Results
            .SelectMany(static result => result.GeneratedSources)
            .Select(static source => source.HintName)
            .ToList();

    /// <summary>
    /// The text of a generated file, or an empty string when nothing was emitted under that name.
    /// </summary>
    public string GetSource(string hintName) =>
        runResult.Results
            .SelectMany(static result => result.GeneratedSources)
            .Where(source => source.HintName == hintName)
            .Select(static source => source.SourceText.ToString())
            .FirstOrDefault() ?? string.Empty;

    public string AllSources() =>
        string.Concat(
            runResult.Results
                .SelectMany(static result => result.GeneratedSources)
                .Select(static source => source.SourceText.ToString()));

    /// <summary>
    /// The errors of the compilation the generated sources were added to; an empty sequence proves
    /// the emitted code is valid C# against the real NetPub assemblies.
    /// </summary>
    public IReadOnlyList<Diagnostic> CompilationErrors() =>
        outputCompilation
            .GetDiagnostics()
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ToList();

    public void AssertCompiles()
    {
        var errors = CompilationErrors();

        Assert.True(
            errors.Count == 0,
            "The generated code did not compile:" +
            Environment.NewLine +
            string.Join(Environment.NewLine, errors));
    }
}
