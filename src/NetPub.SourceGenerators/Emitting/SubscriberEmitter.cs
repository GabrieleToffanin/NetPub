using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using NetPub.SourceGenerators.Models;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace NetPub.SourceGenerators.Emitting;

internal static class SubscriberEmitter
{
    public static SourceText Emit(SubscriberModel model)
    {
        var messageType = SyntaxNames.FromDisplayString(model.MessageType);
        var payloadType = SyntaxNames.FromDisplayString(model.PayloadType);

        var typeDeclaration = TypeDeclarationFactory.Create(
            model.Declaration,
            GetInterfaceImplementationSyntax(messageType, payloadType, model.Provider),
            CreateGetMessageType(messageType),
            CreateGetTransport(model.Provider, model.Transport),
            CreateGetSubscriberCount(model.SubscriberCount),
            MakeSubscriptionMethodDeclarationFactory.CreateMakeSubscriptionMethodDeclaration(
                messageType,
                payloadType,
                model.Provider));

        return SourceFileFactory.Create(model.Declaration, typeDeclaration);
    }

    private static NameSyntax GetInterfaceImplementationSyntax(
        TypeSyntax messageType,
        TypeSyntax payloadType,
        ProviderKind provider)
    {
        return provider switch
        {
            ProviderKind.InMemory => SyntaxNames.GenericType(
                NetPubTypes.InMemorySubscribingNamespace,
                "IInMemorySubscriber",
                messageType,
                payloadType),
            _ => SyntaxNames.GenericType(
                NetPubTypes.SubscribingNamespace,
                "ISubscriber",
                messageType,
                payloadType)
        };
    }

    private static MemberDeclarationSyntax CreateGetMessageType(TypeSyntax messageType) =>
        CreateStaticMethod(
            SyntaxNames.Type("System", "Type"),
            "GetMessageType",
            TypeOfExpression(messageType));

    private static MemberDeclarationSyntax CreateGetTransport(
        ProviderKind provider,
        TransportKind transport) =>
        CreateStaticMethod(
            SyntaxNames.Type(NetPubTypes.TransportNamespace, "SubscriberTransport"),
            "GetTransport",
            SyntaxNames.EnumMember(
                SyntaxNames.Type(NetPubTypes.TransportNamespace, "SubscriberTransport"),
                GetTransportKind(provider, transport)));

    private static string GetTransportKind(ProviderKind provider, TransportKind transport)
    {
        if (provider == ProviderKind.InMemory)
        {
            return "Memory";
        }

        return transport switch
        {
            TransportKind.Queue => "Queue",
            TransportKind.Topic => "Topic",
            _ => "Memory"
        };
    }

    private static MemberDeclarationSyntax CreateGetSubscriberCount(int subscriberCount) =>
        CreateStaticMethod(
            PredefinedType(Token(SyntaxKind.IntKeyword)),
            "GetSubscriberCount",
            LiteralExpression(
                SyntaxKind.NumericLiteralExpression,
                Literal(subscriberCount)));

    private static MemberDeclarationSyntax CreateStaticMethod(
        TypeSyntax returnType,
        string name,
        ExpressionSyntax body) =>
        MethodDeclaration(returnType, Identifier(name))
            .AddModifiers(
                Token(SyntaxKind.PublicKeyword),
                Token(SyntaxKind.StaticKeyword))
            .WithExpressionBody(ArrowExpressionClause(body))
            .WithSemicolonToken(Token(SyntaxKind.SemicolonToken));
}
