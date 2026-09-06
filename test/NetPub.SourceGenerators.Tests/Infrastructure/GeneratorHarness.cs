using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.Extensions.DependencyInjection;
using NetPub.AzureServiceBus;
using NetPub.Contracts.Messaging;
using NetPub.Contracts.Resilience;
using NetPub.InMemory.Subscribing;
using NetPub.Publishing;
using NetPub.RabbitMq;
using RabbitMQ.Client;
using Azure.Messaging.ServiceBus;

namespace NetPub.SourceGenerators.Tests.Infrastructure;

/// <summary>
/// Drives the NetPub generators over an in-memory compilation so the tests can assert the emitted
/// source, the reported diagnostics and the incremental caching behaviour.
/// </summary>
internal static class GeneratorHarness
{
    private const string AssemblyName = "NetPub.GeneratorTests.Subject";

    private static readonly MetadataReference[] References = LoadReferences();

    private static readonly CSharpParseOptions ParseOptions =
        new(LanguageVersion.Latest);

    public static GeneratorOutput Run(string source, params IIncrementalGenerator[] generators)
    {
        var driver = CreateDriver(generators, trackSteps: false)
            .RunGeneratorsAndUpdateCompilation(
                CreateCompilation(source),
                out var outputCompilation,
                out var diagnostics);

        return new GeneratorOutput(
            diagnostics,
            outputCompilation,
            driver.GetRunResult());
    }

    /// <summary>
    /// Runs the generators twice over equivalent compilations and returns the reasons recorded for
    /// every tracked step of the second run: a well behaved generator only reports cached steps.
    /// </summary>
    public static IReadOnlyList<IncrementalStepRunReason> RunTwiceAndCollectStepReasons(
        string source,
        params IIncrementalGenerator[] generators)
    {
        var driver = CreateDriver(generators, trackSteps: true)
            .RunGenerators(CreateCompilation(source));

        var secondRun = driver
            .RunGenerators(CreateCompilation(source))
            .GetRunResult();

        return secondRun.Results
            .SelectMany(static result => result.TrackedOutputSteps)
            .SelectMany(static step => step.Value)
            .SelectMany(static step => step.Outputs)
            .Select(static output => output.Reason)
            .ToList();
    }

    private static GeneratorDriver CreateDriver(IIncrementalGenerator[] generators, bool trackSteps) =>
        CSharpGeneratorDriver.Create(
            generators.Select(GeneratorExtensions.AsSourceGenerator).ToImmutableArray(),
            parseOptions: ParseOptions,
            optionsProvider: null,
            driverOptions: new GeneratorDriverOptions(
                IncrementalGeneratorOutputKind.None,
                trackIncrementalGeneratorSteps: trackSteps));

    private static CSharpCompilation CreateCompilation(string source) =>
        CSharpCompilation.Create(
            AssemblyName,
            [CSharpSyntaxTree.ParseText(source, ParseOptions)],
            References,
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));

    /// <summary>
    /// The compilation under test needs the very assemblies this test project runs against: they
    /// are exactly the ones the host loaded, so the trusted platform assembly list is used as is.
    /// </summary>
    private static MetadataReference[] LoadReferences()
    {
        var assemblies = (string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")
            ?? throw new InvalidOperationException(
                "The trusted platform assembly list is not available.");

        var referencedProjectAssemblies = new[]
        {
            typeof(IMessage).Assembly,
            typeof(RetryPolicy).Assembly,
            typeof(IServiceCollection).Assembly,
            typeof(IPublisher).Assembly,
            typeof(IInMemorySubscriber<,>).Assembly,
            typeof(NetPub.AzureServiceBus.DependencyInjectionExtensions).Assembly,
            typeof(NetPub.RabbitMq.DependencyInjectionExtensions).Assembly,
            typeof(IConnectionFactory).Assembly,
            typeof(ServiceBusClient).Assembly
        };

        return assemblies
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Where(static path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(static path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .Concat(referencedProjectAssemblies
                .Select(static assembly => MetadataReference.CreateFromFile(assembly.Location)))
            .GroupBy(static reference => reference.Display, StringComparer.OrdinalIgnoreCase)
            .Select(static group => group.First())
            .ToArray();
    }
}
