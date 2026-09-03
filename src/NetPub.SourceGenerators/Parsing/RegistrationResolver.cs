using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using NetPub.SourceGenerators.Diagnostics;
using NetPub.SourceGenerators.Models;

namespace NetPub.SourceGenerators.Parsing;

internal static class RegistrationResolver
{
    public static ImmutableArray<EntityRegistration> Resolve(
        ImmutableArray<EntityRegistration> declaredEntities,
        ImmutableArray<SubscriberRegistration> subscribers,
        out ImmutableArray<DiagnosticInfo> diagnostics)
    {
        var entitiesByMessageType = new Dictionary<string, EntityRegistration>(
            StringComparer.Ordinal);
        var reportedDiagnostics = ImmutableArray.CreateBuilder<DiagnosticInfo>();

        foreach (var entity in Sort(declaredEntities))
        {
            AddDeclaredEntity(entitiesByMessageType, entity, reportedDiagnostics);
        }

        foreach (var subscriber in SortSubscribers(subscribers))
        {
            AddImplicitEntity(entitiesByMessageType, subscriber);
        }

        diagnostics = reportedDiagnostics.ToImmutable();

        return Sort(entitiesByMessageType.Values);
    }

    private static void AddDeclaredEntity(
        IDictionary<string, EntityRegistration> entitiesByMessageType,
        EntityRegistration entity,
        ImmutableArray<DiagnosticInfo>.Builder diagnostics)
    {
        if (!entitiesByMessageType.TryGetValue(entity.MessageType, out var existing))
        {
            entitiesByMessageType.Add(entity.MessageType, entity);
            return;
        }

        if (existing.Transport != entity.Transport)
        {
            diagnostics.Add(CreateDiagnostic(
                DiagnosticDescriptors.ConflictingEntityConfiguration,
                entity));
            return;
        }

        if (existing.Source == EntitySource.Configuration &&
            entity.Source == EntitySource.Configuration)
        {
            diagnostics.Add(CreateDiagnostic(
                DiagnosticDescriptors.DuplicateEntityConfiguration,
                entity));
        }
    }

    private static void AddImplicitEntity(
        IDictionary<string, EntityRegistration> entitiesByMessageType,
        SubscriberRegistration subscriber)
    {
        if (entitiesByMessageType.ContainsKey(subscriber.MessageType))
        {
            return;
        }

        entitiesByMessageType.Add(
            subscriber.MessageType,
            new EntityRegistration(
                subscriber.MessageType,
                subscriber.Transport,
                subscriber.Provider,
                null,
                EntitySource.Subscriber,
                null));
    }

    private static DiagnosticInfo CreateDiagnostic(
        DiagnosticDescriptor descriptor,
        EntityRegistration entity) =>
        new(descriptor, entity.Location, GetDisplayName(entity.MessageType));

    private static string GetDisplayName(string fullyQualifiedName) =>
        fullyQualifiedName.StartsWith("global::", StringComparison.Ordinal)
            ? fullyQualifiedName.Substring("global::".Length)
            : fullyQualifiedName;

    private static ImmutableArray<EntityRegistration> Sort(
        IEnumerable<EntityRegistration> entities)
    {
        var sorted = new List<EntityRegistration>(entities);
        sorted.Sort(static (left, right) =>
        {
            var comparison = left.Source.CompareTo(right.Source);

            return comparison != 0
                ? comparison
                : string.CompareOrdinal(left.MessageType, right.MessageType);
        });

        return sorted.ToImmutableArray();
    }

    private static ImmutableArray<SubscriberRegistration> SortSubscribers(
        ImmutableArray<SubscriberRegistration> subscribers)
    {
        var sorted = new List<SubscriberRegistration>(subscribers);
        sorted.Sort(static (left, right) =>
            string.CompareOrdinal(left.SubscriberType, right.SubscriberType));

        return sorted.ToImmutableArray();
    }
}
