using System.Collections.Generic;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace NetPub.SourceGenerators.Emitting;

/// <summary>
/// Small SyntaxFactory shortcuts shared by the emitters producing method bodies.
/// </summary>
internal static class SyntaxBuilders
{
    public static InvocationExpressionSyntax Invoke(
        ExpressionSyntax target,
        string methodName,
        params ExpressionSyntax[] arguments) =>
        Invoke(target, IdentifierName(methodName), arguments);

    public static InvocationExpressionSyntax InvokeGeneric(
        ExpressionSyntax target,
        string methodName,
        TypeSyntax typeArgument,
        params ExpressionSyntax[] arguments) =>
        Invoke(
            target,
            GenericName(Identifier(methodName))
                .WithTypeArgumentList(TypeArgumentList(SingletonSeparatedList(typeArgument))),
            arguments);

    public static InvocationExpressionSyntax Invoke(
        ExpressionSyntax target,
        SimpleNameSyntax method,
        params ExpressionSyntax[] arguments) =>
        InvocationExpression(
                MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression, target, method))
            .WithArgumentList(Arguments(arguments));

    public static ArgumentListSyntax Arguments(params ExpressionSyntax[] arguments)
    {
        var list = new ArgumentSyntax[arguments.Length];
        for (var index = 0; index < arguments.Length; index++)
        {
            list[index] = Argument(arguments[index]);
        }

        return ArgumentList(SeparatedList(list));
    }

    public static ParameterSyntax Parameter(string name, TypeSyntax type) =>
        SyntaxFactory.Parameter(Identifier(name)).WithType(type);

    public static ParameterSyntax OptionalParameter(string name, TypeSyntax type) =>
        Parameter(name, NullableType(type))
            .WithDefault(EqualsValueClause(LiteralExpression(SyntaxKind.NullLiteralExpression)));

    public static ParameterSyntax ThisParameter(string name, TypeSyntax type) =>
        Parameter(name, type).AddModifiers(Token(SyntaxKind.ThisKeyword));

    public static SimpleLambdaExpressionSyntax BlockLambda(
        string parameterName,
        IEnumerable<StatementSyntax> statements) =>
        SimpleLambdaExpression(SyntaxFactory.Parameter(Identifier(parameterName)))
            .WithBlock(Block(statements));

    public static SimpleLambdaExpressionSyntax ExpressionLambda(
        string parameterName,
        ExpressionSyntax body) =>
        SimpleLambdaExpression(SyntaxFactory.Parameter(Identifier(parameterName)))
            .WithExpressionBody(body);

    /// <summary>
    /// <c>new TConfiguration().Configure(options)</c> wrapped in an <c>options =&gt;</c> lambda.
    /// </summary>
    public static ExpressionSyntax ConfigureLambda(string configurationType) =>
        ExpressionLambda(
            "options",
            Invoke(
                ObjectCreationExpression(SyntaxNames.FromDisplayString(configurationType))
                    .WithArgumentList(ArgumentList()),
                "Configure",
                IdentifierName("options")));

    /// <summary>
    /// <c>target?.Invoke(argument);</c>
    /// </summary>
    public static StatementSyntax InvokeIfNotNull(string target, string argument) =>
        ExpressionStatement(
            ConditionalAccessExpression(
                IdentifierName(target),
                InvocationExpression(MemberBindingExpression(IdentifierName("Invoke")))
                    .WithArgumentList(Arguments(IdentifierName(argument)))));

    public static StatementSyntax ThrowInvalidOperation(string message) =>
        ThrowStatement(
            ObjectCreationExpression(SyntaxNames.Type("System", "InvalidOperationException"))
                .WithArgumentList(
                    Arguments(
                        LiteralExpression(SyntaxKind.StringLiteralExpression, Literal(message)))));

    public static MethodDeclarationSyntax PublicStaticMethod(
        TypeSyntax returnType,
        string name,
        params ParameterSyntax[] parameters) =>
        MethodDeclaration(returnType, Identifier(name))
            .AddModifiers(Token(SyntaxKind.PublicKeyword), Token(SyntaxKind.StaticKeyword))
            .WithParameterList(ParameterList(SeparatedList(parameters)));

    public static MethodDeclarationSyntax PublicMethod(
        TypeSyntax returnType,
        string name,
        params ParameterSyntax[] parameters) =>
        MethodDeclaration(returnType, Identifier(name))
            .AddModifiers(Token(SyntaxKind.PublicKeyword))
            .WithParameterList(ParameterList(SeparatedList(parameters)));

    public static MethodDeclarationSyntax WithArrowBody(
        this MethodDeclarationSyntax method,
        ExpressionSyntax body) =>
        method
            .WithExpressionBody(ArrowExpressionClause(body))
            .WithSemicolonToken(Token(SyntaxKind.SemicolonToken));
}
