using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NetPub.SourceGenerators.Emitting;
using NetPub.SourceGenerators.Models;
using NetPub.SourceGenerators.Parsing;

namespace NetPub.SourceGenerators;

[Generator(LanguageNames.CSharp)]
public sealed class RegistrationGenerator : IIncrementalGenerator
{
    private const string ServiceCollectionMetadataName =
        "Microsoft.Extensions.DependencyInjection.IServiceCollection";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var subscribers = CreateProvider(
            context,
            NetPubTypes.HandlesMessageAttribute,
            static (syntaxContext, cancellationToken) =>
                RegistrationParser.ParseSubscriber(syntaxContext, cancellationToken));

        var queues = CreateProvider(
            context,
            NetPubTypes.QueueConfigurationAttribute,
            static (syntaxContext, cancellationToken) =>
                RegistrationParser.ParseEntityConfiguration(
                    syntaxContext,
                    TransportKind.Queue,
                    cancellationToken));

        var topics = CreateProvider(
            context,
            NetPubTypes.TopicConfigurationAttribute,
            static (syntaxContext, cancellationToken) =>
                RegistrationParser.ParseEntityConfiguration(
                    syntaxContext,
                    TransportKind.Topic,
                    cancellationToken));

        var messages = CreateProvider(
            context,
            NetPubTypes.TransportAttribute,
            static (syntaxContext, cancellationToken) =>
                RegistrationParser.ParseMessageTransport(syntaxContext, cancellationToken));

        var subscriptions = CreateProvider(
            context,
            NetPubTypes.SubscriberConfigurationAttribute,
            static (syntaxContext, cancellationToken) =>
                RegistrationParser.ParseSubscriptionConfiguration(
                    syntaxContext,
                    cancellationToken));

        var supportsDependencyInjection = context.CompilationProvider.Select(
            static (compilation, _) =>
                compilation.GetTypeByMetadataName(ServiceCollectionMetadataName) is not null);

        var declaredEntities = queues.Collect()
            .Combine(topics.Collect())
            .Combine(messages.Collect())
            .Select(static (values, _) => new EquatableArray<EntityRegistration>(
                values.Left.Left
                    .AddRange(values.Left.Right)
                    .AddRange(values.Right)));

        var registrations = declaredEntities
            .Combine(subscribers.Collect().Select(static (values, _) =>
                new EquatableArray<SubscriberRegistration>(values)))
            .Combine(subscriptions.Collect().Select(static (values, _) =>
                new EquatableArray<SubscriptionRegistration>(values)))
            .Combine(supportsDependencyInjection);

        context.RegisterSourceOutput(registrations, static (productionContext, values) =>
            Execute(
                productionContext,
                values.Left.Left.Left,
                values.Left.Left.Right,
                values.Left.Right,
                values.Right));
    }

    private static IncrementalValuesProvider<TRegistration> CreateProvider<TRegistration>(
        IncrementalGeneratorInitializationContext context,
        string attributeMetadataName,
        System.Func<GeneratorAttributeSyntaxContext, System.Threading.CancellationToken,
            TRegistration?> transform)
        where TRegistration : class =>
        context.SyntaxProvider
            .ForAttributeWithMetadataName(
                attributeMetadataName,
                static (node, _) => node is TypeDeclarationSyntax,
                transform)
            .Where(static registration => registration is not null)
            .Select(static (registration, _) => registration!);

    private static void Execute(
        SourceProductionContext context,
        EquatableArray<EntityRegistration> declaredEntities,
        EquatableArray<SubscriberRegistration> subscribers,
        EquatableArray<SubscriptionRegistration> subscriptions,
        bool supportsDependencyInjection)
    {
        if (!supportsDependencyInjection ||
            (declaredEntities.Count == 0 && subscribers.Count == 0))
        {
            return;
        }

        var subscriberRegistrations = subscribers.ToImmutableArray();
        var azureSubscribers = subscriberRegistrations
            .Where(static subscriber => subscriber.Provider == ProviderKind.AzureServiceBus)
            .ToImmutableArray();
        var inMemorySubscribers = subscriberRegistrations
            .Where(static subscriber => subscriber.Provider == ProviderKind.InMemory)
            .ToImmutableArray();
        var azureDeclaredEntities = declaredEntities
            .Where(static entity => entity.Transport != TransportKind.Memory)
            .ToImmutableArray();

        if (azureDeclaredEntities.IsEmpty && azureSubscribers.IsEmpty &&
            inMemorySubscribers.IsEmpty)
        {
            return;
        }

        var entities = RegistrationResolver.Resolve(
            azureDeclaredEntities,
            azureSubscribers,
            out var diagnostics);

        foreach (var diagnostic in diagnostics)
        {
            context.ReportDiagnostic(diagnostic.ToDiagnostic());
        }

        if (!diagnostics.IsEmpty)
        {
            return;
        }

        var azureModel = new RegistrationModel(
            new EquatableArray<EntityRegistration>(entities),
            new EquatableArray<SubscriberRegistration>(SortSubscribers(azureSubscribers)),
            subscriptions);
        var inMemoryModel = new RegistrationModel(
            new EquatableArray<EntityRegistration>(ImmutableArray<EntityRegistration>.Empty),
            new EquatableArray<SubscriberRegistration>(
                SortSubscribers(inMemorySubscribers)),
            new EquatableArray<SubscriptionRegistration>(
                ImmutableArray<SubscriptionRegistration>.Empty));

        context.AddSource(
            "NetPubServiceCollectionExtensions.g.cs",
            RegistrationEmitter.Emit(azureModel, inMemoryModel));
    }

    private static ImmutableArray<SubscriberRegistration> SortSubscribers(
        ImmutableArray<SubscriberRegistration> subscribers) =>
        subscribers
            .OrderBy(static subscriber => subscriber.SubscriberType, System.StringComparer.Ordinal)
            .ToImmutableArray();
}
