using System.Collections.Generic;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using NetPub.SourceGenerators.Models;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;
using static NetPub.SourceGenerators.Emitting.SyntaxBuilders;

namespace NetPub.SourceGenerators.Emitting;

/// <summary>
/// Emits the aggregated <c>AddNetPub</c> entry point of an assembly together with the
/// <c>NetPubBuilder</c> it configures. Both types are internal so that every project of a solution
/// can carry its own copy without ambiguity; each copy wires the modules of the assemblies it sees.
/// </summary>
internal static class RegistrationEmitter
{
    public const string HintName = "NetPubServiceCollectionExtensions.g.cs";

    private const string Namespace = "NetPub";
    private const string ExtensionsTypeName = "NetPubServiceCollectionExtensions";
    private const string BuilderTypeName = "NetPubBuilder";
    private const string AddNetPub = "AddNetPub";

    private const string ServicesParameter = "services";
    private const string ServicesField = "_services";
    private const string ConfigureParameter = "configure";
    private const string ConnectionStringParameter = "connectionString";
    private const string AdministrationConnectionStringParameter = "administrationConnectionString";
    private const string ConnectionFactoryParameter = "connectionFactory";
    private const string BuilderParameter = "builder";
    private const string NetPubParameter = "netPub";

    private const string AzureConfiguredField = "_azureServiceBusConfigured";
    private const string RabbitMqConfiguredField = "_rabbitMqConfigured";

    public static SourceText Emit(ImmutableArray<ModuleReference> modules)
    {
        var providers = ProviderSet.None;
        foreach (var module in modules)
        {
            providers |= module.Providers;
        }

        return SourceFileFactory.Create(
            Namespace,
            CreateExtensions(providers),
            CreateBuilder(modules, providers));
    }

    private static MemberDeclarationSyntax CreateExtensions(ProviderSet providers)
    {
        var members = new List<MemberDeclarationSyntax>();
        if (providers.Has(ProviderSet.InMemory))
        {
            members.Add(CreateInMemoryOverload());
        }

        var hasAzure = providers.Has(ProviderSet.AzureServiceBus);
        var hasRabbitMq = providers.Has(ProviderSet.RabbitMq);
        if (hasAzure && !hasRabbitMq)
        {
            members.AddRange(CreateAzureServiceBusOverloads());
        }
        else if (hasRabbitMq && !hasAzure)
        {
            members.AddRange(CreateRabbitMqOverloads());
        }

        members.Add(CreateBuilderOverload());

        return ClassDeclaration(Identifier(ExtensionsTypeName))
            .AddModifiers(Token(SyntaxKind.InternalKeyword), Token(SyntaxKind.StaticKeyword))
            .AddMembers(members.ToArray());
    }

    // AddNetPub(): only the in-memory subscribers, no remote provider required.
    private static MemberDeclarationSyntax CreateInMemoryOverload() =>
        CreateAddNetPubMethod(ServicesOnly())
            .WithBody(
                Block(
                    ExpressionStatement(
                        Invoke(IdentifierName(BuilderTypeName), "AddInMemory", IdentifierName(ServicesParameter))),
                    ReturnStatement(IdentifierName(ServicesParameter))));

    private static IEnumerable<MemberDeclarationSyntax> CreateAzureServiceBusOverloads()
    {
        var configureType = SyntaxNames.Action(ProviderTypeNames.AzureServiceBus.Builder());

        yield return CreateForwardingOverload(
            ServicesOnly(Parameter(ConnectionStringParameter, StringType())),
            IdentifierName(ConnectionStringParameter),
            IdentifierName(ConnectionStringParameter),
            EmptyStaticLambda());

        yield return CreateForwardingOverload(
            ServicesOnly(
                Parameter(ConnectionStringParameter, StringType()),
                Parameter(ConfigureParameter, configureType)),
            IdentifierName(ConnectionStringParameter),
            IdentifierName(ConnectionStringParameter),
            IdentifierName(ConfigureParameter));

        yield return CreateForwardingOverload(
            ServicesOnly(
                Parameter(ConnectionStringParameter, StringType()),
                Parameter(AdministrationConnectionStringParameter, StringType())),
            IdentifierName(ConnectionStringParameter),
            IdentifierName(AdministrationConnectionStringParameter),
            EmptyStaticLambda());

        yield return CreateAddNetPubMethod(
                ServicesOnly(
                    Parameter(ConnectionStringParameter, StringType()),
                    Parameter(AdministrationConnectionStringParameter, StringType()),
                    Parameter(ConfigureParameter, configureType)))
            .WithArrowBody(
                CreateAddNetPubInvocation(
                    ExpressionLambda(
                        NetPubParameter,
                        Invoke(
                            IdentifierName(NetPubParameter),
                            "UseAzureServiceBus",
                            IdentifierName(ConnectionStringParameter),
                            IdentifierName(AdministrationConnectionStringParameter),
                            IdentifierName(ConfigureParameter)))));
    }

    private static IEnumerable<MemberDeclarationSyntax> CreateRabbitMqOverloads()
    {
        var configureType = SyntaxNames.Action(ProviderTypeNames.RabbitMq.Builder());

        yield return CreateForwardingOverload(
            ServicesOnly(Parameter(ConnectionStringParameter, StringType())),
            IdentifierName(ConnectionStringParameter),
            EmptyStaticLambda());

        yield return CreateAddNetPubMethod(
                ServicesOnly(
                    Parameter(ConnectionStringParameter, StringType()),
                    Parameter(ConfigureParameter, configureType)))
            .WithArrowBody(
                CreateAddNetPubInvocation(
                    ExpressionLambda(
                        NetPubParameter,
                        Invoke(
                            IdentifierName(NetPubParameter),
                            "UseRabbitMq",
                            IdentifierName(ConnectionStringParameter),
                            IdentifierName(ConfigureParameter)))));
    }

    // AddNetPub(Action<NetPubBuilder>): the entry point every other overload forwards to.
    private static MemberDeclarationSyntax CreateBuilderOverload() =>
        CreateAddNetPubMethod(
                ServicesOnly(Parameter(ConfigureParameter, SyntaxNames.Action(IdentifierName(BuilderTypeName)))))
            .WithBody(
                Block(
                    LocalDeclarationStatement(
                        VariableDeclaration(IdentifierName("var"))
                            .AddVariables(
                                VariableDeclarator(Identifier(BuilderParameter))
                                    .WithInitializer(
                                        EqualsValueClause(
                                            ObjectCreationExpression(IdentifierName(BuilderTypeName))
                                                .WithArgumentList(Arguments(IdentifierName(ServicesParameter))))))),
                    ExpressionStatement(
                        InvocationExpression(IdentifierName(ConfigureParameter))
                            .WithArgumentList(Arguments(IdentifierName(BuilderParameter)))),
                    ExpressionStatement(Invoke(IdentifierName(BuilderParameter), "Complete")),
                    ReturnStatement(IdentifierName(ServicesParameter))));

    private static MemberDeclarationSyntax CreateForwardingOverload(
        ParameterSyntax[] parameters,
        params ExpressionSyntax[] forwardedArguments)
    {
        var arguments = new ExpressionSyntax[forwardedArguments.Length + 1];
        arguments[0] = IdentifierName(ServicesParameter);
        forwardedArguments.CopyTo(arguments, 1);

        return CreateAddNetPubMethod(parameters)
            .WithArrowBody(InvocationExpression(IdentifierName(AddNetPub)).WithArgumentList(Arguments(arguments)));
    }

    private static InvocationExpressionSyntax CreateAddNetPubInvocation(ExpressionSyntax configure) =>
        InvocationExpression(IdentifierName(AddNetPub))
            .WithArgumentList(Arguments(IdentifierName(ServicesParameter), configure));

    private static MethodDeclarationSyntax CreateAddNetPubMethod(ParameterSyntax[] parameters) =>
        PublicStaticMethod(SyntaxNames.ServiceCollection, AddNetPub, parameters);

    private static ParameterSyntax[] ServicesOnly(params ParameterSyntax[] others)
    {
        var parameters = new ParameterSyntax[others.Length + 1];
        parameters[0] = ThisParameter(ServicesParameter, SyntaxNames.ServiceCollection);
        others.CopyTo(parameters, 1);

        return parameters;
    }

    private static MemberDeclarationSyntax CreateBuilder(
        ImmutableArray<ModuleReference> modules,
        ProviderSet providers)
    {
        var members = new List<MemberDeclarationSyntax>
        {
            CreateField(ServicesField, SyntaxNames.ServiceCollection, isReadOnly: true),
        };

        if (providers.Has(ProviderSet.AzureServiceBus))
        {
            members.Add(CreateField(AzureConfiguredField, BoolType(), isReadOnly: false));
        }

        if (providers.Has(ProviderSet.RabbitMq))
        {
            members.Add(CreateField(RabbitMqConfiguredField, BoolType(), isReadOnly: false));
        }

        members.Add(CreateBuilderConstructor());

        if (providers.Has(ProviderSet.AzureServiceBus))
        {
            members.AddRange(CreateUseAzureServiceBus(modules));
        }

        if (providers.Has(ProviderSet.RabbitMq))
        {
            members.AddRange(CreateUseRabbitMq(modules));
        }

        members.Add(CreateComplete(providers));

        if (providers.Has(ProviderSet.InMemory))
        {
            members.Add(CreateAddInMemory(modules));
        }

        return ClassDeclaration(Identifier(BuilderTypeName))
            .AddModifiers(Token(SyntaxKind.InternalKeyword), Token(SyntaxKind.SealedKeyword))
            .AddMembers(members.ToArray());
    }

    private static MemberDeclarationSyntax CreateBuilderConstructor() =>
        ConstructorDeclaration(Identifier(BuilderTypeName))
            .AddModifiers(Token(SyntaxKind.InternalKeyword))
            .WithParameterList(
                ParameterList(SingletonSeparatedList(Parameter(ServicesParameter, SyntaxNames.ServiceCollection))))
            .WithBody(
                Block(
                    ExpressionStatement(
                        AssignmentExpression(
                            SyntaxKind.SimpleAssignmentExpression,
                            IdentifierName(ServicesField),
                            IdentifierName(ServicesParameter)))));

    private static IEnumerable<MemberDeclarationSyntax> CreateUseAzureServiceBus(
        ImmutableArray<ModuleReference> modules)
    {
        var providerTypes = ProviderTypeNames.AzureServiceBus;
        var configureType = SyntaxNames.Action(providerTypes.Builder());

        yield return PublicMethod(
                IdentifierName(BuilderTypeName),
                "UseAzureServiceBus",
                Parameter(ConnectionStringParameter, StringType()),
                OptionalParameter(ConfigureParameter, configureType))
            .WithArrowBody(
                InvocationExpression(IdentifierName("UseAzureServiceBus"))
                    .WithArgumentList(
                        Arguments(
                            IdentifierName(ConnectionStringParameter),
                            IdentifierName(ConnectionStringParameter),
                            IdentifierName(ConfigureParameter))));

        yield return PublicMethod(
                IdentifierName(BuilderTypeName),
                "UseAzureServiceBus",
                Parameter(ConnectionStringParameter, StringType()),
                Parameter(AdministrationConnectionStringParameter, StringType()),
                OptionalParameter(ConfigureParameter, configureType))
            .WithBody(
                CreateUseProviderBody(
                    AzureConfiguredField,
                    Invoke(
                        SyntaxNames.Type(NetPubTypes.AzureServiceBusNamespace, "DependencyInjectionExtensions"),
                        "AddAzureServiceBus",
                        IdentifierName(ServicesField),
                        IdentifierName(ConnectionStringParameter),
                        IdentifierName(AdministrationConnectionStringParameter),
                        CreateModulesLambda(modules, ProviderSet.AzureServiceBus, providerTypes, invokeConfigure: true))));
    }

    private static IEnumerable<MemberDeclarationSyntax> CreateUseRabbitMq(
        ImmutableArray<ModuleReference> modules)
    {
        var providerTypes = ProviderTypeNames.RabbitMq;
        var configureType = SyntaxNames.Action(providerTypes.Builder());
        var connectionFactoryType = SyntaxNames.Type(NetPubTypes.RabbitMqClientNamespace, "IConnectionFactory");

        yield return PublicMethod(
                IdentifierName(BuilderTypeName),
                "UseRabbitMq",
                Parameter(ConnectionStringParameter, StringType()),
                OptionalParameter(ConfigureParameter, configureType))
            .WithBody(
                CreateUseProviderBody(
                    RabbitMqConfiguredField,
                    CreateAddRabbitMqInvocation(modules, providerTypes, IdentifierName(ConnectionStringParameter))));

        yield return PublicMethod(
                IdentifierName(BuilderTypeName),
                "UseRabbitMq",
                Parameter(ConnectionFactoryParameter, connectionFactoryType),
                OptionalParameter(ConfigureParameter, configureType))
            .WithBody(
                CreateUseProviderBody(
                    RabbitMqConfiguredField,
                    CreateAddRabbitMqInvocation(modules, providerTypes, IdentifierName(ConnectionFactoryParameter))));
    }

    private static InvocationExpressionSyntax CreateAddRabbitMqInvocation(
        ImmutableArray<ModuleReference> modules,
        ProviderTypeNames providerTypes,
        ExpressionSyntax connectionArgument) =>
        Invoke(
            SyntaxNames.Type(NetPubTypes.RabbitMqNamespace, "DependencyInjectionExtensions"),
            "AddRabbitMq",
            IdentifierName(ServicesField),
            connectionArgument,
            CreateModulesLambda(modules, ProviderSet.RabbitMq, providerTypes, invokeConfigure: true));

    private static BlockSyntax CreateUseProviderBody(
        string configuredField,
        InvocationExpressionSyntax registration) =>
        Block(
            ExpressionStatement(
                AssignmentExpression(
                    SyntaxKind.SimpleAssignmentExpression,
                    IdentifierName(configuredField),
                    LiteralExpression(SyntaxKind.TrueLiteralExpression))),
            ExpressionStatement(registration),
            ReturnStatement(ThisExpression()));

    // Complete() runs after the user's configure callback: it rejects forgotten remote providers
    // and registers the in-memory subscribers, which need no user input.
    private static MemberDeclarationSyntax CreateComplete(ProviderSet providers)
    {
        var statements = new List<StatementSyntax>();
        if (providers.Has(ProviderSet.AzureServiceBus))
        {
            statements.Add(CreateMissingProviderGuard(
                AzureConfiguredField,
                "Azure Service Bus subscribers are declared but UseAzureServiceBus was not called on the NetPub builder."));
        }

        if (providers.Has(ProviderSet.RabbitMq))
        {
            statements.Add(CreateMissingProviderGuard(
                RabbitMqConfiguredField,
                "RabbitMQ subscribers are declared but UseRabbitMq was not called on the NetPub builder."));
        }

        if (providers.Has(ProviderSet.InMemory))
        {
            statements.Add(
                ExpressionStatement(Invoke(IdentifierName(BuilderTypeName), "AddInMemory", IdentifierName(ServicesField))));
        }

        return MethodDeclaration(PredefinedType(Token(SyntaxKind.VoidKeyword)), Identifier("Complete"))
            .AddModifiers(Token(SyntaxKind.InternalKeyword))
            .WithBody(Block(statements));
    }

    private static StatementSyntax CreateMissingProviderGuard(string configuredField, string message) =>
        IfStatement(
            PrefixUnaryExpression(SyntaxKind.LogicalNotExpression, IdentifierName(configuredField)),
            Block(ThrowInvalidOperation(message)));

    private static MemberDeclarationSyntax CreateAddInMemory(ImmutableArray<ModuleReference> modules) =>
        MethodDeclaration(PredefinedType(Token(SyntaxKind.VoidKeyword)), Identifier("AddInMemory"))
            .AddModifiers(Token(SyntaxKind.InternalKeyword), Token(SyntaxKind.StaticKeyword))
            .WithParameterList(
                ParameterList(SingletonSeparatedList(Parameter(ServicesParameter, SyntaxNames.ServiceCollection))))
            .WithBody(
                Block(
                    ExpressionStatement(
                        Invoke(
                            SyntaxNames.Type(NetPubTypes.InMemoryNamespace, "DependencyInjectionExtensions"),
                            "AddInMemory",
                            IdentifierName(ServicesParameter),
                            CreateModulesLambda(modules, ProviderSet.InMemory, ProviderTypeNames.InMemory, invokeConfigure: false)))));

    /// <summary>
    /// <c>builder =&gt; { Module1.ConfigureX(builder); Module2.ConfigureX(builder); configure?.Invoke(builder); }</c>
    /// </summary>
    private static ExpressionSyntax CreateModulesLambda(
        ImmutableArray<ModuleReference> modules,
        ProviderSet provider,
        ProviderTypeNames providerTypes,
        bool invokeConfigure)
    {
        var statements = new List<StatementSyntax>();
        foreach (var module in modules)
        {
            if (module.Providers.Has(provider))
            {
                statements.Add(
                    ExpressionStatement(
                        Invoke(
                            SyntaxNames.FromDisplayString(module.FullyQualifiedTypeName),
                            providerTypes.ConfigureMethodName,
                            IdentifierName(BuilderParameter))));
            }
        }

        if (invokeConfigure)
        {
            statements.Add(InvokeIfNotNull(ConfigureParameter, BuilderParameter));
        }

        return BlockLambda(BuilderParameter, statements);
    }

    private static MemberDeclarationSyntax CreateField(string name, TypeSyntax type, bool isReadOnly)
    {
        var field = FieldDeclaration(VariableDeclaration(type).AddVariables(VariableDeclarator(Identifier(name))))
            .AddModifiers(Token(SyntaxKind.PrivateKeyword));

        return isReadOnly ? field.AddModifiers(Token(SyntaxKind.ReadOnlyKeyword)) : field;
    }

    private static ExpressionSyntax EmptyStaticLambda() =>
        SimpleLambdaExpression(SyntaxFactory.Parameter(Identifier("_")))
            .WithModifiers(TokenList(Token(SyntaxKind.StaticKeyword)))
            .WithBlock(Block());

    private static TypeSyntax StringType() => PredefinedType(Token(SyntaxKind.StringKeyword));

    private static TypeSyntax BoolType() => PredefinedType(Token(SyntaxKind.BoolKeyword));
}
