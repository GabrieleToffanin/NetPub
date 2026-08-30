using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NetPub.SourceGenerators.Models;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace NetPub.SourceGenerators.Emitting;

internal static class MakeSubscriptionMethodDeclarationFactory
{
    internal static MemberDeclarationSyntax CreateMakeSubscriptionMethodDeclaration(
        TypeSyntax messageType,
        TypeSyntax payloadType,
        ProviderKind provider)
    {
        return provider switch
        {
            ProviderKind.InMemory => CreateInMemoryMakeSubscriptionMethodDeclaration(
                messageType,
                payloadType),
            _ => CreateAzureServiceBusMakeSubscriptionMethodDeclaration(
                messageType,
                payloadType)
        };
    }

    private static MemberDeclarationSyntax CreateInMemoryMakeSubscriptionMethodDeclaration(
        TypeSyntax messageType,
        TypeSyntax payloadType)
    {
        return MethodDeclaration(
                SyntaxNames.Type(
                    NetPubTypes.InMemorySubscribingNamespace,
                    "IInMemorySubscriberConfiguration"),
                Identifier("MakeSubscription"))
            .AddModifiers(
                Token(SyntaxKind.PublicKeyword),
                Token(SyntaxKind.StaticKeyword))
            .WithParameterList(CreateInMemoryMakeSubscriptionParameters())
            .WithExpressionBody(
                ArrowExpressionClause(
                    CreateInMemoryRegistrationInvocation(messageType, payloadType)))
            .WithSemicolonToken(Token(SyntaxKind.SemicolonToken));
    }

    private static MemberDeclarationSyntax CreateAzureServiceBusMakeSubscriptionMethodDeclaration(
        TypeSyntax messageType,
        TypeSyntax payloadType)
    {
        return MethodDeclaration(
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
    }

    private static ParameterListSyntax CreateMakeSubscriptionParameters() =>
        ParameterList(
            SeparatedList(
            [
                Parameter(Identifier("subscriberType"))
                    .WithType(SyntaxNames.Type("System", "Type")),
                Parameter(Identifier("transport"))
                    .WithType(SyntaxNames.Type(NetPubTypes.TransportNamespace, "SubscriberTransport")),
                Parameter(Identifier("subscriptionConfiguration"))
                    .WithType(
                        NullableType(
                            SyntaxNames.Type(
                                NetPubTypes.AdministrationNamespace,
                                "CreateSubscriptionOptions"))),
                Parameter(Identifier("subscriberCount"))
                    .WithType(PredefinedType(Token(SyntaxKind.IntKeyword)))
            ]));

    private static ParameterListSyntax CreateInMemoryMakeSubscriptionParameters() =>
        ParameterList(
            SeparatedList(
            [
                Parameter(Identifier("subscriberType"))
                    .WithType(SyntaxNames.Type("System", "Type"))
            ]));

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
                                SeparatedList([messageType, payloadType])))))
            .WithArgumentList(
                ArgumentList(
                    SeparatedList(
                    [
                        Argument(IdentifierName("subscriberType")),
                        Argument(IdentifierName("transport")),
                        Argument(IdentifierName("subscriptionConfiguration")),
                        Argument(IdentifierName("subscriberCount"))
                    ])));

    private static ExpressionSyntax CreateInMemoryRegistrationInvocation(
        TypeSyntax messageType,
        TypeSyntax payloadType) =>
        InvocationExpression(
                MemberAccessExpression(
                    SyntaxKind.SimpleMemberAccessExpression,
                    SyntaxNames.Type(
                        NetPubTypes.InMemorySubscribingNamespace,
                        "InMemorySubscriberRegistrationFactory"),
                    GenericName(Identifier("Create"))
                        .WithTypeArgumentList(
                            TypeArgumentList(
                                SeparatedList([messageType, payloadType])))))
            .WithArgumentList(
                ArgumentList(
                    SeparatedList(
                    [
                        Argument(IdentifierName("subscriberType"))
                    ])));
}