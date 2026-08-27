using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace NetPub.SourceGenerators.Emitting;

internal static class SyntaxNames
{
    public static NameSyntax Namespace(string @namespace) =>
        (NameSyntax)ParseName("global::" + @namespace);

    public static NameSyntax Type(string @namespace, string name) =>
        QualifiedName(Namespace(@namespace), IdentifierName(name));

    public static NameSyntax GenericType(
        string @namespace,
        string name,
        params TypeSyntax[] typeArguments) =>
        QualifiedName(
            Namespace(@namespace),
            GenericName(Identifier(name))
                .WithTypeArgumentList(TypeArgumentList(SeparatedList(typeArguments))));

    public static TypeSyntax FromDisplayString(string fullyQualifiedName) =>
        ParseTypeName(fullyQualifiedName);

    public static ExpressionSyntax EnumMember(NameSyntax enumType, string member) =>
        MemberAccessExpression(
            SyntaxKind.SimpleMemberAccessExpression,
            enumType,
            IdentifierName(member));
}
