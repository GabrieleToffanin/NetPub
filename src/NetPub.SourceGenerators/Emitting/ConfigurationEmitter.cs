using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using NetPub.SourceGenerators.Models;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace NetPub.SourceGenerators.Emitting;

internal static class ConfigurationEmitter
{
    public static SourceText Emit(ConfigurationModel model)
    {
        var typeDeclaration = model.Kind == ConfigurationKind.Subscription
            ? TypeDeclarationFactory.Create(
                model.Declaration,
                GetInterfaceType(model.Kind),
                CreateGetSubscriberType(model.TargetType!))
            : TypeDeclarationFactory.Create(
                model.Declaration,
                GetInterfaceType(model.Kind));

        return SourceFileFactory.Create(model.Declaration, typeDeclaration);
    }

    private static NameSyntax GetInterfaceType(ConfigurationKind kind) =>
        SyntaxNames.Type(
            NetPubTypes.ConfigurationNamespace,
            kind switch
            {
                ConfigurationKind.Queue => "IQueueConfiguration",
                ConfigurationKind.Topic => "ITopicConfiguration",
                _ => "ISubscriptionConfiguration"
            });

    private static MemberDeclarationSyntax CreateGetSubscriberType(string subscriberType) =>
        MethodDeclaration(
                SyntaxNames.Type("System", "Type"),
                Identifier("GetSubscriberType"))
            .AddModifiers(
                Token(SyntaxKind.PublicKeyword),
                Token(SyntaxKind.StaticKeyword))
            .WithExpressionBody(
                ArrowExpressionClause(
                    TypeOfExpression(SyntaxNames.FromDisplayString(subscriberType))))
            .WithSemicolonToken(Token(SyntaxKind.SemicolonToken));
}
