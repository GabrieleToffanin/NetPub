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
        var interfaceType = ProviderTypeNames.For(model.Provider).ConfigurationInterface(model.Kind);
        var typeDeclaration = model.Kind == ConfigurationKind.Subscription
            ? TypeDeclarationFactory.Create(
                model.Declaration,
                interfaceType,
                CreateGetSubscriberType(model.TargetType!))
            : TypeDeclarationFactory.Create(model.Declaration, interfaceType);

        return SourceFileFactory.Create(model.Declaration, typeDeclaration);
    }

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