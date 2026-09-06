using System.Collections.Generic;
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
        var resultType = model.ResultType is null
            ? null
            : SyntaxNames.FromDisplayString(model.ResultType);
        var providerTypes = ProviderTypeNames.For(model.Provider);

        var members = new List<MemberDeclarationSyntax>
        {
            CreateGetMessageType(messageType),
            CreateGetTransport(model.Transport),
            CreateGetSubscriberCount(model.SubscriberCount)
        };

        if (model.Retry is not null)
        {
            members.Add(CreateGetRetryPolicy(model.Retry));
        }

        members.Add(
            MakeSubscriptionMethodDeclarationFactory.Create(
                messageType,
                payloadType,
                model.Provider,
                resultType));

        var typeDeclaration = TypeDeclarationFactory.Create(
            model.Declaration,
            resultType is null
                ? providerTypes.SubscriberInterface(messageType, payloadType)
                : providerTypes.SubscriberInterface(messageType, payloadType, resultType),
            members.ToArray());

        return SourceFileFactory.Create(model.Declaration, typeDeclaration);
    }

    private static MemberDeclarationSyntax CreateGetMessageType(TypeSyntax messageType) =>
        CreateStaticMethod(
            SyntaxNames.Type("System", "Type"),
            "GetMessageType",
            TypeOfExpression(messageType));

    private static MemberDeclarationSyntax CreateGetTransport(TransportKind transport) =>
        CreateStaticMethod(
            SyntaxNames.SubscriberTransport,
            "GetTransport",
            SyntaxNames.EnumMember(SyntaxNames.SubscriberTransport, transport.ToString()));

    private static MemberDeclarationSyntax CreateGetSubscriberCount(int subscriberCount) =>
        CreateStaticMethod(
            PredefinedType(Token(SyntaxKind.IntKeyword)),
            "GetSubscriberCount",
            Int32Literal(subscriberCount));

    /// <summary>
    /// <c>public static RetryPolicy? GetRetryPolicy() => new RetryPolicy(n, TimeSpan.FromMilliseconds(a), TimeSpan.FromMilliseconds(b));</c>
    /// </summary>
    private static MemberDeclarationSyntax CreateGetRetryPolicy(RetryPolicyModel retry)
    {
        var retryPolicyType = SyntaxNames.Type(NetPubTypes.ResilienceNamespace, "RetryPolicy");

        var body = ObjectCreationExpression(retryPolicyType)
            .WithArgumentList(
                ArgumentList(
                    SeparatedList(
                        new[]
                        {
                            Argument(Int32Literal(retry.MaxAttempts)),
                            Argument(TimeSpanFromMilliseconds(retry.InitialDelayMilliseconds)),
                            Argument(TimeSpanFromMilliseconds(retry.MaxDelayMilliseconds))
                        })));

        return CreateStaticMethod(NullableType(retryPolicyType), "GetRetryPolicy", body);
    }

    private static ExpressionSyntax TimeSpanFromMilliseconds(int milliseconds) =>
        InvocationExpression(
                MemberAccessExpression(
                    SyntaxKind.SimpleMemberAccessExpression,
                    SyntaxNames.Type("System", "TimeSpan"),
                    IdentifierName("FromMilliseconds")))
            .WithArgumentList(
                ArgumentList(SingletonSeparatedList(Argument(Int32Literal(milliseconds)))));

    private static LiteralExpressionSyntax Int32Literal(int value) =>
        LiteralExpression(SyntaxKind.NumericLiteralExpression, Literal(value));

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