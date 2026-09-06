using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NetPub.SourceGenerators.Diagnostics;
using NetPub.SourceGenerators.Emitting;
using NetPub.SourceGenerators.Models;
using NetPub.SourceGenerators.Parsing;

namespace NetPub.SourceGenerators;

/// <summary>
/// Emits the registration module of the current assembly and the aggregated <c>AddNetPub</c>
/// that wires it together with the modules of every referenced assembly.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class RegistrationGenerator : IIncrementalGenerator
{
    private static readonly ProviderKind[] RemoteProviders =
    [
        ProviderKind.AzureServiceBus,
        ProviderKind.RabbitMq
    ];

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

        var compilationInfo = context.CompilationProvider.Select(
            static (compilation, _) => ReferencedModuleParser.Parse(compilation));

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
            .Combine(compilationInfo);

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
        Func<GeneratorAttributeSyntaxContext, CancellationToken, TRegistration?> transform)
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
        CompilationInfo compilationInfo)
    {
        var localModule = CreateLocalModule(
            context,
            compilationInfo.AssemblyName,
            declaredEntities,
            subscribers,
            subscriptions);
        if (localModule is not null)
        {
            context.AddSource(ModuleEmitter.HintName, ModuleEmitter.Emit(localModule));
        }

        var modules = CollectModules(localModule, compilationInfo.ReferencedModules);
        if (modules.IsEmpty || !compilationInfo.SupportsDependencyInjection)
        {
            return;
        }

        context.AddSource(RegistrationEmitter.HintName, RegistrationEmitter.Emit(modules));
    }

    /// <summary>
    /// Builds the module of the current assembly, or <see langword="null"/> when it declares
    /// nothing or when its declarations are inconsistent (the diagnostics are reported here).
    /// </summary>
    private static ModuleModel? CreateLocalModule(
        SourceProductionContext context,
        string assemblyName,
        EquatableArray<EntityRegistration> declaredEntities,
        EquatableArray<SubscriberRegistration> subscribers,
        EquatableArray<SubscriptionRegistration> subscriptions)
    {
        var registrations = ImmutableArray.CreateBuilder<RegistrationModel>();
        var hasDiagnostics = false;

        foreach (var provider in RemoteProviders)
        {
            var registration = ResolveRemoteProvider(
                provider,
                declaredEntities,
                subscribers,
                subscriptions,
                out var diagnostics);

            foreach (var diagnostic in diagnostics)
            {
                context.ReportDiagnostic(diagnostic.ToDiagnostic());
            }

            hasDiagnostics |= !diagnostics.IsEmpty;
            if (!registration.IsEmpty)
            {
                registrations.Add(registration);
            }
        }

        var inMemorySubscribers = FilterSubscribers(subscribers, ProviderKind.InMemory);
        foreach (var diagnostic in FindDuplicateResultSubscribers(inMemorySubscribers))
        {
            context.ReportDiagnostic(diagnostic.ToDiagnostic());
            hasDiagnostics = true;
        }

        var inMemory = new RegistrationModel(
            ProviderKind.InMemory,
            new EquatableArray<EntityRegistration>(ImmutableArray<EntityRegistration>.Empty),
            new EquatableArray<SubscriberRegistration>(inMemorySubscribers),
            new EquatableArray<SubscriptionRegistration>(ImmutableArray<SubscriptionRegistration>.Empty));
        if (!inMemory.IsEmpty)
        {
            registrations.Add(inMemory);
        }

        return hasDiagnostics || registrations.Count == 0
            ? null
            : new ModuleModel(
                ModuleEmitter.CreateTypeName(assemblyName),
                new EquatableArray<RegistrationModel>(registrations.ToImmutable()));
    }

    /// <summary>
    /// A message carrying a result has a single caller waiting for it, so it cannot be handled by
    /// more than one subscriber of the compilation.
    /// </summary>
    private static IEnumerable<DiagnosticInfo> FindDuplicateResultSubscribers(
        ImmutableArray<SubscriberRegistration> subscribers)
    {
        var countsByMessageType = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var subscriber in subscribers)
        {
            if (!subscriber.HasResult)
            {
                continue;
            }

            countsByMessageType.TryGetValue(subscriber.MessageType, out var count);
            countsByMessageType[subscriber.MessageType] = count + 1;
        }

        foreach (var subscriber in subscribers)
        {
            if (subscriber.HasResult && countsByMessageType[subscriber.MessageType] > 1)
            {
                yield return new DiagnosticInfo(
                    DiagnosticDescriptors.DuplicateResultSubscriber,
                    subscriber.Location,
                    GetDisplayName(subscriber.MessageType));
            }
        }
    }

    private static string GetDisplayName(string fullyQualifiedName) =>
        fullyQualifiedName.StartsWith("global::", StringComparison.Ordinal)
            ? fullyQualifiedName.Substring("global::".Length)
            : fullyQualifiedName;

    private static RegistrationModel ResolveRemoteProvider(
        ProviderKind provider,
        EquatableArray<EntityRegistration> declaredEntities,
        EquatableArray<SubscriberRegistration> subscribers,
        EquatableArray<SubscriptionRegistration> subscriptions,
        out ImmutableArray<DiagnosticInfo> diagnostics)
    {
        var providerSubscribers = FilterSubscribers(subscribers, provider);
        var entities = RegistrationResolver.Resolve(
            FilterEntities(declaredEntities, provider),
            providerSubscribers,
            out diagnostics);

        return new RegistrationModel(
            provider,
            new EquatableArray<EntityRegistration>(entities),
            new EquatableArray<SubscriberRegistration>(providerSubscribers),
            new EquatableArray<SubscriptionRegistration>(FilterSubscriptions(subscriptions, provider)));
    }

    private static ImmutableArray<ModuleReference> CollectModules(
        ModuleModel? localModule,
        EquatableArray<ModuleReference> referencedModules)
    {
        var modules = ImmutableArray.CreateBuilder<ModuleReference>();
        modules.AddRange(referencedModules);

        // The local module runs last so that its explicit entities are applied after the
        // defaults requested by referenced modules; the builders make the order irrelevant anyway.
        if (localModule is not null)
        {
            modules.Add(new ModuleReference(localModule.GetFullyQualifiedName(), localModule.GetProviders()));
        }

        return modules.ToImmutable();
    }

    private static ImmutableArray<EntityRegistration> FilterEntities(
        EquatableArray<EntityRegistration> entities,
        ProviderKind provider)
    {
        var filtered = ImmutableArray.CreateBuilder<EntityRegistration>();
        foreach (var entity in entities)
        {
            if (entity.Provider == provider)
            {
                filtered.Add(entity);
            }
        }

        return filtered.ToImmutable();
    }

    private static ImmutableArray<SubscriberRegistration> FilterSubscribers(
        EquatableArray<SubscriberRegistration> subscribers,
        ProviderKind provider)
    {
        var filtered = new List<SubscriberRegistration>();
        foreach (var subscriber in subscribers)
        {
            if (subscriber.Provider == provider)
            {
                filtered.Add(subscriber);
            }
        }

        filtered.Sort(static (left, right) =>
            string.CompareOrdinal(left.SubscriberType, right.SubscriberType));

        return filtered.ToImmutableArray();
    }

    private static ImmutableArray<SubscriptionRegistration> FilterSubscriptions(
        EquatableArray<SubscriptionRegistration> subscriptions,
        ProviderKind provider)
    {
        var filtered = ImmutableArray.CreateBuilder<SubscriptionRegistration>();
        foreach (var subscription in subscriptions)
        {
            if (subscription.Provider == provider)
            {
                filtered.Add(subscription);
            }
        }

        return filtered.ToImmutable();
    }
}