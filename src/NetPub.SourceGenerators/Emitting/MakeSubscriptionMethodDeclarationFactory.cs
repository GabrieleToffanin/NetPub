using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NetPub.SourceGenerators.Models;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace NetPub.SourceGenerators.Emitting;

/// <summary>
/// Emits the static <c>MakeSubscription</c> member that turns a subscriber type into the
/// registration object of its provider.
/// </summary>
internal static class MakeSubscriptionMethodDeclarationFactory
{
    private const string SubscriberTypeParameter = "subscriberType";
    private const string TransportParameter = "transport";
    private const string SubscriptionConfigurationParameter = "subscriptionConfiguration";
    private const string SubscriberCountParameter = "subscriberCount";

    public static MemberDeclarationSyntax Create(
        TypeSyntax messageType,
        TypeSyntax payloadType,
        ProviderKind provider,
        TypeSyntax? resultType = null)
    {
        var providerTypes = ProviderTypeNames.For(provider);
        var parameters = provider == ProviderKind.InMemory
            ? new[] { CreateSubscriberTypeParameter() }
            : new[]
            {
                CreateSubscriberTypeParameter(),
                Parameter(Identifier(TransportParameter)).WithType(SyntaxNames.SubscriberTransport),
                Parameter(Identifier(SubscriptionConfigurationParameter))
                    .WithType(NullableType(providerTypes.SubscriptionOptions())),
                Parameter(Identifier(SubscriberCountParameter))
                    .WithType(PredefinedType(Token(SyntaxKind.IntKeyword)))
            };

        var typeArguments = resultType is null
            ? new[] { messageType, payloadType }
            : new[] { messageType, payloadType, resultType };

        return MethodDeclaration(
                providerTypes.SubscriberConfigurationInterface(),
                Identifier("MakeSubscription"))
            .AddModifiers(
                Token(SyntaxKind.PublicKeyword),
                Token(SyntaxKind.StaticKeyword))
            .WithParameterList(ParameterList(SeparatedList(parameters)))
            .WithExpressionBody(
                ArrowExpressionClause(
                    CreateFactoryInvocation(providerTypes, typeArguments, parameters)))
            .WithSemicolonToken(Token(SyntaxKind.SemicolonToken));
    }

    // The interface parameter carries [DynamicallyAccessedMembers]; the implementation must too,
    // otherwise the trimmer reports IL2092 on every generated subscriber.
    private static ParameterSyntax CreateSubscriberTypeParameter() =>
        Parameter(Identifier(SubscriberTypeParameter))
            .WithType(SyntaxNames.Type("System", "Type"))
            .AddAttributeLists(AttributeList(SingletonSeparatedList(SyntaxNames.PublicConstructorsAttribute())));

    private static ExpressionSyntax CreateFactoryInvocation(
        ProviderTypeNames providerTypes,
        TypeSyntax[] typeArguments,
        ParameterSyntax[] parameters)
    {
        var arguments = new ArgumentSyntax[parameters.Length];
        for (var index = 0; index < parameters.Length; index++)
        {
            arguments[index] = Argument(IdentifierName(parameters[index].Identifier));
        }

        return InvocationExpression(
                MemberAccessExpression(
                    SyntaxKind.SimpleMemberAccessExpression,
                    providerTypes.RegistrationFactory(),
                    GenericName(Identifier("Create"))
                        .WithTypeArgumentList(
                            TypeArgumentList(SeparatedList(typeArguments)))))
            .WithArgumentList(ArgumentList(SeparatedList(arguments)));
    }
}