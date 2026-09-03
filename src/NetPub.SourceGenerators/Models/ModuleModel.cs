namespace NetPub.SourceGenerators.Models;

/// <summary>
/// The generated module of the current assembly: one <c>Configure*</c> method per provider it
/// declares registrations for.
/// </summary>
internal sealed record ModuleModel(
    string TypeName,
    EquatableArray<RegistrationModel> Registrations)
{
    public const string Namespace = "NetPub.Generated";

    public string GetFullyQualifiedName() => "global::" + Namespace + "." + TypeName;

    public ProviderSet GetProviders()
    {
        var providers = ProviderSet.None;
        foreach (var registration in Registrations)
        {
            providers |= registration.Provider.ToProviderSet();
        }

        return providers;
    }
}