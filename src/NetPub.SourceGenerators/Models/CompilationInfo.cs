namespace NetPub.SourceGenerators.Models;

/// <summary>
/// The facts about the compilation the registration generator depends on.
/// </summary>
internal sealed record CompilationInfo(
    string AssemblyName,
    bool SupportsDependencyInjection,
    EquatableArray<ModuleReference> ReferencedModules);