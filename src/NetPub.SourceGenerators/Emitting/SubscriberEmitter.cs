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
            SyntaxNames.GenericType(
                NetPubTypes.SubscribingNamespace,
                "ISubscriber",
                messageType,
                payloadType),
            CreateGetMessageType(messageType),
            CreateGetTransport(model.Transport),
            CreateGetSubscriberCount(model.SubscriberCount),
            CreateMakeSubscription(messageType, payloadType));

        return SourceFileFactory.Create(model.Declaration, typeDeclaration);
    }

    private static MemberDeclarationSyntax CreateGetMessageType(TypeSyntax messageType) =>
        CreateStaticMethod(
            SyntaxNames.Type("System", "Type"),
            "GetMessageType",
            TypeOfExpression(messageType));

    private static MemberDeclarationSyntax CreateGetTransport(TransportKind transport) =>
        CreateStaticMethod(
            SubscriberTransportType,
            "GetTransport",
            SyntaxNames.EnumMember(
                SubscriberTransportType,
                transport == TransportKind.Topic ? "Topic" : "Queue"));

    private static MemberDeclarationSyntax CreateGetSubscriberCount(int subscriberCount) =>
        CreateStaticMethod(
            PredefinedType(Token(SyntaxKind.IntKeyword)),
            "GetSubscriberCount",
            LiteralExpression(
                SyntaxKind.NumericLiteralExpression,
                Literal(subscriberCount)));

    private static MemberDeclarationSyntax CreateMakeSubscription(
        TypeSyntax messageType,
        TypeSyntax payloadType) =>
        MethodDeclaration(
                SyntaxNames.Type(
                    NetPubTypes.SubscribingNamespace,
                    "ISubscriberConfiguration"),
                Identifier("MakeSubscription"))
            .AddModifiers(
                Token(SyntaxKind.PublicKeyword),
                Token(SyntaxKind.StaticKeyword))
            .WithParameterList(CreateMakeSubscriptionParameters())
            .WithExpressionBody(
                ArrowExpressionClause(
                    CreateRegistrationInvocation(messageType, payloadType)))
            .WithSemicolonToken(Token(SyntaxKind.SemicolonToken));

    private static ParameterListSyntax CreateMakeSubscriptionParameters() =>
        ParameterList(
            SeparatedList(
                new[]
                {
                    Parameter(Identifier("subscriberType"))
                        .WithType(SyntaxNames.Type("System", "Type")),
                    Parameter(Identifier("transport"))
                        .WithType(SubscriberTransportType),
                    Parameter(Identifier("subscriptionConfiguration"))
                        .WithType(
                            NullableType(
                                SyntaxNames.Type(
                                    NetPubTypes.AdministrationNamespace,
                                    "CreateSubscriptionOptions"))),
                    Parameter(Identifier("subscriberCount"))
                        .WithType(PredefinedType(Token(SyntaxKind.IntKeyword)))
                }));

    private static ExpressionSyntax CreateRegistrationInvocation(
        TypeSyntax messageType,
        TypeSyntax payloadType) =>
        InvocationExpression(
                MemberAccessExpression(
                    SyntaxKind.SimpleMemberAccessExpression,
                    SyntaxNames.Type(
                        NetPubTypes.SubscribingNamespace,
                        "SubscriberRegistrationFactory"),
                    GenericName(Identifier("Create"))
                        .WithTypeArgumentList(
                            TypeArgumentList(
                                SeparatedList(new[] { messageType, payloadType })))))
            .WithArgumentList(
                ArgumentList(
                    SeparatedList(
                        new[]
                        {
                            Argument(IdentifierName("subscriberType")),
                            Argument(IdentifierName("transport")),
                            Argument(IdentifierName("subscriptionConfiguration")),
                            Argument(IdentifierName("subscriberCount"))
                        })));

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

    private static NameSyntax SubscriberTransportType =>
        SyntaxNames.Type(NetPubTypes.SubscribingNamespace, "SubscriberTransport");
}
