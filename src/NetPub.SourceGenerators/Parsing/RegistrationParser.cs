using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NetPub.SourceGenerators.Models;

namespace NetPub.SourceGenerators.Parsing;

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
                model.Provider);
    }

    public static EntityRegistration? ParseEntityConfiguration(
        GeneratorAttributeSyntaxContext context,
        TransportKind transport,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!TryGetValidDeclaration(context, out var symbol, out var declaration))
        {
            return null;
        }

        var messageType = ConfigurationParser.GetTargetType(context);

        return messageType is null
            ? null
            : new EntityRegistration(
                messageType,
                transport,
                DeclarationParser.Create(symbol!).GetFullyQualifiedName(),
                EntitySource.Configuration,
                LocationInfo.CreateFrom(declaration!.Identifier.GetLocation()));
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
        if (payloadType is null)
        {
            return null;
        }

        var transport = AttributeParser.GetInt32(symbol, NetPubTypes.TransportAttribute) switch
        {
            1 => TransportKind.Topic,
            2 => TransportKind.Memory,
            _ => TransportKind.Queue
        };

        return new EntityRegistration(
            MessageParser.ToFullyQualifiedName(symbol),
            transport,
            null,
            EntitySource.Message,
            LocationInfo.CreateFrom(context.TargetNode));
    }

    public static SubscriptionRegistration? ParseSubscriptionConfiguration(
        GeneratorAttributeSyntaxContext context,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!TryGetValidDeclaration(context, out var symbol, out _))
        {
            return null;
        }

        var subscriberType = ConfigurationParser.GetTargetType(context);

        return subscriberType is null
            ? null
            : new SubscriptionRegistration(
                subscriberType,
                DeclarationParser.Create(symbol!).GetFullyQualifiedName());
    }

    private static bool TryGetValidDeclaration(
        GeneratorAttributeSyntaxContext context,
        out INamedTypeSymbol? symbol,
        out TypeDeclarationSyntax? declaration)
    {
        symbol = (INamedTypeSymbol)context.TargetSymbol;
        declaration = (TypeDeclarationSyntax)context.TargetNode;

        return DeclarationParser.Validate(symbol, declaration) is null;
    }
}
