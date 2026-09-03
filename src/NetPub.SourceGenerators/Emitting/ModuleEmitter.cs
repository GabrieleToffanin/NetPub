using System.Collections.Generic;
using System.Text;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using NetPub.SourceGenerators.Models;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;
using static NetPub.SourceGenerators.Emitting.SyntaxBuilders;

namespace NetPub.SourceGenerators.Emitting;

/// <summary>
/// Emits the per-assembly module: a public static class with one <c>Configure*</c> method per
/// provider, plus the <c>[assembly: NetPubModule]</c> attribute that lets referencing assemblies
/// discover it.
/// </summary>
internal static class ModuleEmitter
{
    public const string HintName = "NetPubModule.g.cs";

    private const string BuilderParameter = "builder";

    public static SourceText Emit(ModuleModel model)
    {
        var members = new List<MemberDeclarationSyntax>();
        foreach (var registration in model.Registrations)
        {
            if (!registration.IsEmpty)
            {
                members.Add(CreateConfigureMethod(registration));
            }
        }

        var moduleDeclaration = ClassDeclaration(Identifier(model.TypeName))
            .AddModifiers(Token(SyntaxKind.PublicKeyword), Token(SyntaxKind.StaticKeyword))
            .AddMembers(members.ToArray());

        return SourceFileFactory.Create(
            CompilationUnit()
                .AddAttributeLists(CreateModuleAttribute(model))
                .AddMembers(
                    FileScopedNamespaceDeclaration(ParseName(ModuleModel.Namespace))
                        .AddMembers(moduleDeclaration)));
    }

    private static AttributeListSyntax CreateModuleAttribute(ModuleModel model) =>
        AttributeList(
                SingletonSeparatedList(
                    Attribute(SyntaxNames.Type(NetPubTypes.ContractsNamespace, "NetPubModuleAttribute"))
                        .WithArgumentList(
                            AttributeArgumentList(
                                SingletonSeparatedList(
                                    AttributeArgument(
                                        TypeOfExpression(
                                            SyntaxNames.FromDisplayString(model.GetFullyQualifiedName()))))))))
            .WithTarget(AttributeTargetSpecifier(Token(SyntaxKind.AssemblyKeyword)));

    private static MemberDeclarationSyntax CreateConfigureMethod(RegistrationModel registration)
    {
        var providerTypes = ProviderTypeNames.For(registration.Provider);

        return PublicStaticMethod(
                PredefinedType(Token(SyntaxKind.VoidKeyword)),
                providerTypes.ConfigureMethodName,
                Parameter(BuilderParameter, providerTypes.Builder()))
            .WithBody(Block(CreateStatements(registration)));
    }

    private static IEnumerable<StatementSyntax> CreateStatements(RegistrationModel registration)
    {
        foreach (var entity in registration.Entities)
        {
            yield return CreateEntityStatement(entity);
        }

        var subscriptionsBySubscriberType = CreateSubscriptionLookup(registration);
        foreach (var subscriber in registration.Subscribers)
        {
            subscriptionsBySubscriberType.TryGetValue(subscriber.SubscriberType, out var configuration);

            yield return CreateSubscriberStatement(subscriber, configuration);
        }
    }

    // Configuration classes register explicit entities; messages and subscribers only ask for a
    // default one so that several modules can mention the same message without clashing.
    private static StatementSyntax CreateEntityStatement(EntityRegistration entity)
    {
        var isTopic = entity.Transport == TransportKind.Topic;
        if (entity.ConfigurationType is null)
        {
            return CreateBuilderStatement(isTopic ? "EnsureTopic" : "EnsureQueue", entity.MessageType);
        }

        return CreateBuilderStatement(
            isTopic ? "AddTopic" : "AddQueue",
            entity.MessageType,
            ConfigureLambda(entity.ConfigurationType));
    }

    private static StatementSyntax CreateSubscriberStatement(
        SubscriberRegistration subscriber,
        string? subscriptionConfigurationType) =>
        subscriber.Transport == TransportKind.Topic && subscriptionConfigurationType is not null
            ? CreateBuilderStatement(
                "AddSubscriber",
                subscriber.SubscriberType,
                ConfigureLambda(subscriptionConfigurationType))
            : CreateBuilderStatement("AddSubscriber", subscriber.SubscriberType);

    private static StatementSyntax CreateBuilderStatement(
        string methodName,
        string typeArgument,
        params ExpressionSyntax[] arguments) =>
        ExpressionStatement(
            InvokeGeneric(
                IdentifierName(BuilderParameter),
                methodName,
                SyntaxNames.FromDisplayString(typeArgument),
                arguments));

    private static Dictionary<string, string> CreateSubscriptionLookup(RegistrationModel registration)
    {
        var subscriptionsBySubscriberType = new Dictionary<string, string>(System.StringComparer.Ordinal);
        foreach (var subscription in registration.Subscriptions)
        {
            subscriptionsBySubscriberType[subscription.SubscriberType] = subscription.ConfigurationType;
        }

        return subscriptionsBySubscriberType;
    }

    /// <summary>
    /// Builds a module type name from the assembly name: <c>My.Service</c> becomes
    /// <c>MyServiceNetPubModule</c>.
    /// </summary>
    public static string CreateTypeName(string assemblyName)
    {
        var name = new StringBuilder(assemblyName.Length + "NetPubModule".Length);
        foreach (var character in assemblyName)
        {
            if (char.IsLetterOrDigit(character))
            {
                name.Append(character);
            }
        }

        if (name.Length == 0 || char.IsDigit(name[0]))
        {
            name.Insert(0, '_');
        }

        return name.Append("NetPubModule").ToString();
    }
}
