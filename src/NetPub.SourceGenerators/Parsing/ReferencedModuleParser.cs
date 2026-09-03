using System.Collections.Generic;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using NetPub.SourceGenerators.Models;

namespace NetPub.SourceGenerators.Parsing;

/// <summary>
/// Discovers the generated modules of referenced assemblies through their
/// <c>[assembly: NetPubModule]</c> attribute.
/// </summary>
internal static class ReferencedModuleParser
{
    private const string AzureServiceBusMethod = "ConfigureAzureServiceBus";
    private const string RabbitMqMethod = "ConfigureRabbitMq";
    private const string InMemoryMethod = "ConfigureInMemory";

    public static CompilationInfo Parse(Compilation compilation)
    {
        var modules = new List<ModuleReference>();
        foreach (var assembly in compilation.SourceModule.ReferencedAssemblySymbols)
        {
            if (TryParseModule(assembly, out var module))
            {
                modules.Add(module);
            }
        }

        modules.Sort(static (left, right) =>
            string.CompareOrdinal(left.FullyQualifiedTypeName, right.FullyQualifiedTypeName));

        return new CompilationInfo(
            compilation.AssemblyName ?? compilation.Assembly.Name,
            compilation.GetTypeByMetadataName(NetPubTypes.ServiceCollectionType) is not null,
            new EquatableArray<ModuleReference>(modules.ToImmutableArray()));
    }

    private static bool TryParseModule(IAssemblySymbol assembly, out ModuleReference module)
    {
        foreach (var attribute in assembly.GetAttributes())
        {
            if (attribute.AttributeClass?.ToDisplayString() != NetPubTypes.NetPubModuleAttribute ||
                attribute.ConstructorArguments.Length == 0 ||
                attribute.ConstructorArguments[0].Value is not INamedTypeSymbol moduleType)
            {
                continue;
            }

            module = new ModuleReference(
                moduleType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                GetProviders(moduleType));

            return true;
        }

        module = null!;
        return false;
    }

    private static ProviderSet GetProviders(INamedTypeSymbol moduleType)
    {
        var providers = ProviderSet.None;
        if (moduleType.GetMembers(AzureServiceBusMethod).Length > 0)
        {
            providers |= ProviderSet.AzureServiceBus;
        }

        if (moduleType.GetMembers(RabbitMqMethod).Length > 0)
        {
            providers |= ProviderSet.RabbitMq;
        }

        if (moduleType.GetMembers(InMemoryMethod).Length > 0)
        {
            providers |= ProviderSet.InMemory;
        }

        return providers;
    }
}