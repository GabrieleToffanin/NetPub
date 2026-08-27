using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NetPub.SourceGenerators.Diagnostics;
using NetPub.SourceGenerators.Models;

namespace NetPub.SourceGenerators.Parsing;

internal static class DeclarationParser
{
    public static DiagnosticInfo? Validate(
        INamedTypeSymbol symbol,
        TypeDeclarationSyntax declaration)
    {
        if (!declaration.Modifiers.Any(SyntaxKind.PartialKeyword))
        {
            return CreateDiagnostic(
                DiagnosticDescriptors.TypeMustBePartial,
                symbol,
                declaration);
        }

        if (symbol.IsGenericType)
        {
            return CreateDiagnostic(
                DiagnosticDescriptors.TypeMustNotBeGeneric,
                symbol,
                declaration);
        }

        return symbol.ContainingType is null
            ? null
            : CreateDiagnostic(
                DiagnosticDescriptors.TypeMustNotBeNested,
                symbol,
                declaration);
    }

    public static DeclarationInfo Create(INamedTypeSymbol symbol) =>
        new(
            symbol.ContainingNamespace.IsGlobalNamespace
                ? null
                : symbol.ContainingNamespace.ToDisplayString(),
            symbol.Name,
            GetDeclarationKind(symbol),
            symbol.DeclaredAccessibility == Accessibility.Public);

    public static DiagnosticInfo CreateDiagnostic(
        DiagnosticDescriptor descriptor,
        INamedTypeSymbol symbol,
        TypeDeclarationSyntax declaration) =>
        new(
            descriptor,
            LocationInfo.CreateFrom(declaration.Identifier.GetLocation()),
            symbol.Name);

    private static DeclarationKind GetDeclarationKind(INamedTypeSymbol symbol) =>
        symbol.TypeKind switch
        {
            TypeKind.Struct when symbol.IsRecord => DeclarationKind.RecordStruct,
            TypeKind.Struct => DeclarationKind.Struct,
            _ when symbol.IsRecord => DeclarationKind.RecordClass,
            _ => DeclarationKind.Class
        };
}
