using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NetPub.SourceGenerators.Models;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace NetPub.SourceGenerators.Emitting;

internal static class TypeDeclarationFactory
{
    public static TypeDeclarationSyntax Create(
        DeclarationInfo declaration,
        TypeSyntax implementedInterface,
        params MemberDeclarationSyntax[] members)
    {
        var typeDeclaration = (TypeDeclarationSyntax)CreateEmpty(declaration)
            .WithModifiers(CreateModifiers(declaration))
            .AddBaseListTypes(SimpleBaseType(implementedInterface));

        return members.Length == 0
            ? typeDeclaration
            : typeDeclaration.AddMembers(members);
    }

    private static TypeDeclarationSyntax CreateEmpty(DeclarationInfo declaration) =>
        declaration.Kind switch
        {
            DeclarationKind.Class => ClassDeclaration(Identifier(declaration.TypeName)),
            DeclarationKind.Struct => StructDeclaration(Identifier(declaration.TypeName)),
            DeclarationKind.RecordStruct => CreateRecord(
                declaration,
                SyntaxKind.RecordStructDeclaration),
            _ => CreateRecord(declaration, SyntaxKind.RecordDeclaration)
        };

    private static TypeDeclarationSyntax CreateRecord(
        DeclarationInfo declaration,
        SyntaxKind kind)
    {
        var recordDeclaration = RecordDeclaration(
                kind,
                Token(SyntaxKind.RecordKeyword),
                Identifier(declaration.TypeName))
            .WithOpenBraceToken(Token(SyntaxKind.OpenBraceToken))
            .WithCloseBraceToken(Token(SyntaxKind.CloseBraceToken));

        return kind == SyntaxKind.RecordStructDeclaration
            ? recordDeclaration.WithClassOrStructKeyword(Token(SyntaxKind.StructKeyword))
            : recordDeclaration;
    }

    private static SyntaxTokenList CreateModifiers(DeclarationInfo declaration)
    {
        var modifiers = new List<SyntaxToken>
        {
            declaration.IsPublic
                ? Token(SyntaxKind.PublicKeyword)
                : Token(SyntaxKind.InternalKeyword),
            Token(SyntaxKind.PartialKeyword)
        };

        return TokenList(modifiers);
    }
}
