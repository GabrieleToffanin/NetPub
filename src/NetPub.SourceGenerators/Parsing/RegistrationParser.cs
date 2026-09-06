using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NetPub.SourceGenerators.Models;

namespace NetPub.SourceGenerators.Parsing;

/// <summary>
/// Turns the declarations of the current assembly into the registrations its module emits.
/// Invalid declarations are skipped here: their diagnostics are reported by the other generators.
/// </summary>
internal static class RegistrationParser
{
    public static SubscriberRegistration? ParseSubscriber(
        GeneratorAttributeSyntaxContext context,
        CancellationToken cancellationToken)
    {
        var model = SubscriberParser.Parse(context, cancellationToken).Model;

        return model is null
            ? null
            : new SubscriberRegistration(
                model.Declaration.GetFullyQualifiedName(),
                model.MessageType,
                model.Transport,
                model.Provider,
                model.ResultType is not null,
                LocationInfo.CreateFrom(
                    ((TypeDeclarationSyntax)context.TargetNode).Identifier.GetLocation()));
    }

    public static EntityRegistration? ParseEntityConfiguration(
        GeneratorAttributeSyntaxContext context,
        TransportKind transport,
        CancellationToken cancellationToken)
    {
        var model = ConfigurationParser.Parse(
            context,
            transport == TransportKind.Topic ? ConfigurationKind.Topic : ConfigurationKind.Queue,
            cancellationToken).Model;

        return model?.TargetType is null
            ? null
            : new EntityRegistration(
                model.TargetType,
                transport,
                model.Provider,
                model.Declaration.GetFullyQualifiedName(),
                EntitySource.Configuration,
                LocationInfo.CreateFrom(((TypeDeclarationSyntax)context.TargetNode).Identifier.GetLocation()));
    }

    public static EntityRegistration? ParseMessageTransport(
        GeneratorAttributeSyntaxContext context,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var symbol = (INamedTypeSymbol)context.TargetSymbol;
        var payloadType = MessageParser.FindPayloadType(
            context.SemanticModel.Compilation,
            symbol);

        // A message declaring a result never has a broker entity: only the in-memory provider can
        // answer it.
        if (payloadType is null ||
            MessageParser.FindResultType(context.SemanticModel.Compilation, symbol) is not null ||
            !ProviderParser.TryResolve(symbol, null, out var provider) ||
            provider == ProviderKind.InMemory)
        {
            return null;
        }

        var transport = AttributeParser.GetInt32(symbol, NetPubTypes.TransportAttribute) switch
        {
            1 => TransportKind.Topic,
            _ => TransportKind.Queue
        };

        return new EntityRegistration(
            MessageParser.ToFullyQualifiedName(symbol),
            transport,
            provider,
            null,
            EntitySource.Message,
            LocationInfo.CreateFrom(context.TargetNode));
    }

    public static SubscriptionRegistration? ParseSubscriptionConfiguration(
        GeneratorAttributeSyntaxContext context,
        CancellationToken cancellationToken)
    {
        var model = ConfigurationParser.Parse(
            context,
            ConfigurationKind.Subscription,
            cancellationToken).Model;

        return model?.TargetType is null
            ? null
            : new SubscriptionRegistration(
                model.TargetType,
                model.Declaration.GetFullyQualifiedName(),
                model.Provider);
    }
}