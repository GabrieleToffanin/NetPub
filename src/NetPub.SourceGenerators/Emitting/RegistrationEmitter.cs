using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using NetPub.SourceGenerators.Models;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace NetPub.SourceGenerators.Emitting;

internal static class RegistrationEmitter
{
    private const string TypeName = "NetPubServiceCollectionExtensions";

    private const string MethodName = "AddNetPub";

    public static SourceText Emit(
        RegistrationModel azureModel,
        RegistrationModel inMemoryModel)
    {
        var declaration = new DeclarationInfo(
            "NetPub",
            TypeName,
            DeclarationKind.Class,
            true);

        var hasAzureRegistrations =
            azureModel.Entities.Count > 0 || azureModel.Subscribers.Count > 0;
        var hasInMemoryRegistrations = inMemoryModel.Subscribers.Count > 0;
        var members = new List<MemberDeclarationSyntax>();

        if (hasInMemoryRegistrations)
        {
            members.Add(CreateInMemoryOverload(inMemoryModel));
        }

        if (hasAzureRegistrations)
        {
            members.Add(CreateDefaultOverload());
            members.Add(CreateConfigurableOverload());
            members.Add(CreateAdministrationOverload());
            members.Add(CreateFullOverload(azureModel, inMemoryModel));
        }

        var typeDeclaration = ClassDeclaration(Identifier(TypeName))
            .AddModifiers(
                Token(SyntaxKind.PublicKeyword),
                Token(SyntaxKind.StaticKeyword))
            .AddMembers(members.ToArray());

        return SourceFileFactory.Create(declaration, typeDeclaration);
    }

    private static MemberDeclarationSyntax CreateInMemoryOverload(
        RegistrationModel model)
    {
        var statements = new StatementSyntax[]
        {
            ExpressionStatement(CreateAddInMemoryInvocation(model)),
            ExpressionStatement(CreateAddPublisherInvocation()),
            ReturnStatement(IdentifierName("services"))
        };

        return CreateMethod(CreateServiceCollectionParameter())
            .WithBody(Block(statements));
    }

    private static MemberDeclarationSyntax CreateDefaultOverload() =>
        CreateForwardingOverload(
            new[]
            {
                CreateServiceCollectionParameter(),
                CreateConnectionStringParameter()
            },
            new[]
            {
                IdentifierName("services"),
                IdentifierName("connectionString"),
                IdentifierName("connectionString"),
                CreateEmptyLambda("_")
            });

    private static MemberDeclarationSyntax CreateConfigurableOverload() =>
        CreateForwardingOverload(
            new[]
            {
                CreateServiceCollectionParameter(),
                CreateConnectionStringParameter(),
                CreateConfigureParameter()
            },
            new ExpressionSyntax[]
            {
                IdentifierName("services"),
                IdentifierName("connectionString"),
                IdentifierName("connectionString"),
                IdentifierName("configure")
            });

    private static MemberDeclarationSyntax CreateAdministrationOverload() =>
        CreateForwardingOverload(
            new[]
            {
                CreateServiceCollectionParameter(),
                CreateConnectionStringParameter(),
                CreateAdministrationConnectionStringParameter()
            },
            new[]
            {
                IdentifierName("services"),
                IdentifierName("connectionString"),
                IdentifierName("administrationConnectionString"),
                CreateEmptyLambda("_")
            });

    private static MemberDeclarationSyntax CreateFullOverload(
        RegistrationModel azureModel,
        RegistrationModel inMemoryModel)
    {
        var statements = new List<StatementSyntax>
        {
            ExpressionStatement(CreateAddAzureServiceBusInvocation(azureModel))
        };

        if (inMemoryModel.Subscribers.Count > 0)
        {
            statements.Add(
                ExpressionStatement(CreateAddInMemoryInvocation(inMemoryModel)));
        }

        statements.Add(ExpressionStatement(CreateAddPublisherInvocation()));
        statements.Add(ReturnStatement(IdentifierName("services")));

        return CreateMethod(
                CreateServiceCollectionParameter(),
                CreateConnectionStringParameter(),
                CreateAdministrationConnectionStringParameter(),
                CreateConfigureParameter())
            .WithBody(Block(statements));
    }

    private static MemberDeclarationSyntax CreateForwardingOverload(
        ParameterSyntax[] parameters,
        ExpressionSyntax[] arguments) =>
        CreateMethod(parameters)
            .WithExpressionBody(
                ArrowExpressionClause(
                    InvocationExpression(IdentifierName(MethodName))
                        .WithArgumentList(
                            ArgumentList(
                                SeparatedList(Array.ConvertAll(arguments, Argument))))))
            .WithSemicolonToken(Token(SyntaxKind.SemicolonToken));

    private static MethodDeclarationSyntax CreateMethod(params ParameterSyntax[] parameters) =>
        MethodDeclaration(ServiceCollectionType, Identifier(MethodName))
            .AddModifiers(
                Token(SyntaxKind.PublicKeyword),
                Token(SyntaxKind.StaticKeyword))
            .WithParameterList(ParameterList(SeparatedList(parameters)));

    private static ParameterSyntax CreateServiceCollectionParameter() =>
        Parameter(Identifier("services"))
            .AddModifiers(Token(SyntaxKind.ThisKeyword))
            .WithType(ServiceCollectionType);

    private static ParameterSyntax CreateConnectionStringParameter() =>
        Parameter(Identifier("connectionString"))
            .WithType(PredefinedType(Token(SyntaxKind.StringKeyword)));

    private static ParameterSyntax CreateAdministrationConnectionStringParameter() =>
        Parameter(Identifier("administrationConnectionString"))
            .WithType(PredefinedType(Token(SyntaxKind.StringKeyword)));

    private static ParameterSyntax CreateConfigureParameter() =>
        Parameter(Identifier("configure"))
            .WithType(
                SyntaxNames.GenericType(
                    "System",
                    "Action",
                    SyntaxNames.Type(
                        NetPubTypes.ConfigurationNamespace,
                        "AzureServiceBusConfigurationBuilder")));

    private static ExpressionSyntax CreateAddAzureServiceBusInvocation(
        RegistrationModel model) =>
        InvocationExpression(
                MemberAccessExpression(
                    SyntaxKind.SimpleMemberAccessExpression,
                    SyntaxNames.Type(
                        NetPubTypes.AzureServiceBusNamespace,
                        "DependencyInjectionExtensions"),
                    IdentifierName("AddAzureServiceBus")))
            .WithArgumentList(
                ArgumentList(
                    SeparatedList(
                        new[]
                        {
                            Argument(IdentifierName("services")),
                            Argument(IdentifierName("connectionString")),
                            Argument(IdentifierName("administrationConnectionString")),
                            Argument(
                                SimpleLambdaExpression(Parameter(Identifier("builder")))
                                    .WithBlock(Block(CreateRegistrationStatements(model))))
                        })));

    private static ExpressionSyntax CreateAddInMemoryInvocation(
        RegistrationModel model) =>
        InvocationExpression(
                MemberAccessExpression(
                    SyntaxKind.SimpleMemberAccessExpression,
                    SyntaxNames.Type(
                        NetPubTypes.InMemoryNamespace,
                        "DependencyInjectionExtensions"),
                    IdentifierName("AddInMemory")))
            .WithArgumentList(
                ArgumentList(
                    SeparatedList(
                        new[]
                        {
                            Argument(IdentifierName("services")),
                            Argument(
                                SimpleLambdaExpression(Parameter(Identifier("builder")))
                                    .WithBlock(
                                        Block(CreateInMemoryRegistrationStatements(model))))
                        })));

    private static ExpressionSyntax CreateAddPublisherInvocation() =>
        InvocationExpression(
                MemberAccessExpression(
                    SyntaxKind.SimpleMemberAccessExpression,
                    SyntaxNames.Type(
                        NetPubTypes.PublishingNamespace,
                        "DependencyInjectionExtensions"),
                    IdentifierName("AddPublisher")))
            .WithArgumentList(
                ArgumentList(
                    SingletonSeparatedList(Argument(IdentifierName("services")))));

    private static IEnumerable<StatementSyntax> CreateRegistrationStatements(
        RegistrationModel model)
    {
        foreach (var entity in model.Entities)
        {
            yield return CreateEntityStatement(entity);
        }

        var subscriptionsBySubscriberType = CreateSubscriptionLookup(model);
        foreach (var subscriber in model.Subscribers)
        {
            yield return CreateSubscriberStatement(subscriber, subscriptionsBySubscriberType);
        }

        yield return ExpressionStatement(
            InvocationExpression(IdentifierName("configure"))
                .WithArgumentList(
                    ArgumentList(SingletonSeparatedList(Argument(IdentifierName("builder"))))));
    }

    private static IEnumerable<StatementSyntax> CreateInMemoryRegistrationStatements(
        RegistrationModel model)
    {
        foreach (var subscriber in model.Subscribers)
        {
            yield return CreateBuilderStatement(
                "AddSubscriber",
                subscriber.SubscriberType,
                null);
        }
    }

    private static StatementSyntax CreateEntityStatement(EntityRegistration entity) =>
        CreateBuilderStatement(
            entity.Transport == TransportKind.Topic ? "AddTopic" : "AddQueue",
            entity.MessageType,
            entity.ConfigurationType is null
                ? CreateEmptyLambda("_")
                : CreateConfigureLambda(entity.ConfigurationType));

    private static StatementSyntax CreateSubscriberStatement(
        SubscriberRegistration subscriber,
        IReadOnlyDictionary<string, string> subscriptionsBySubscriberType) =>
        CreateBuilderStatement(
            "AddSubscriber",
            subscriber.SubscriberType,
            GetSubscriptionArgument(subscriber, subscriptionsBySubscriberType));

    private static ExpressionSyntax? GetSubscriptionArgument(
        SubscriberRegistration subscriber,
        IReadOnlyDictionary<string, string> subscriptionsBySubscriberType) =>
        subscriber.Transport == TransportKind.Topic &&
        subscriptionsBySubscriberType.TryGetValue(
            subscriber.SubscriberType,
            out var configurationType)
            ? CreateConfigureLambda(configurationType)
            : null;

    private static StatementSyntax CreateBuilderStatement(
        string methodName,
        string typeArgument,
        ExpressionSyntax? argument)
    {
        var invocation = InvocationExpression(
            MemberAccessExpression(
                SyntaxKind.SimpleMemberAccessExpression,
                IdentifierName("builder"),
                GenericName(Identifier(methodName))
                    .WithTypeArgumentList(
                        TypeArgumentList(
                            SingletonSeparatedList(
                                SyntaxNames.FromDisplayString(typeArgument))))));

        return ExpressionStatement(
            argument is null
                ? invocation
                : invocation.WithArgumentList(
                    ArgumentList(SingletonSeparatedList(Argument(argument)))));
    }

    private static ExpressionSyntax CreateConfigureLambda(string configurationType) =>
        SimpleLambdaExpression(Parameter(Identifier("options")))
            .WithExpressionBody(
                InvocationExpression(
                        MemberAccessExpression(
                            SyntaxKind.SimpleMemberAccessExpression,
                            ObjectCreationExpression(
                                    SyntaxNames.FromDisplayString(configurationType))
                                .WithArgumentList(ArgumentList()),
                            IdentifierName("Configure")))
                    .WithArgumentList(
                        ArgumentList(
                            SingletonSeparatedList(Argument(IdentifierName("options"))))));

    private static ExpressionSyntax CreateEmptyLambda(string parameterName) =>
        SimpleLambdaExpression(Parameter(Identifier(parameterName)))
            .WithModifiers(TokenList(Token(SyntaxKind.StaticKeyword)))
            .WithBlock(Block());

    private static IReadOnlyDictionary<string, string> CreateSubscriptionLookup(
        RegistrationModel model)
    {
        var subscriptionsBySubscriberType = new Dictionary<string, string>(
            System.StringComparer.Ordinal);

        foreach (var subscription in model.Subscriptions)
        {
            subscriptionsBySubscriberType[subscription.SubscriberType] =
                subscription.ConfigurationType;
        }

        return subscriptionsBySubscriberType;
    }

    private static NameSyntax ServiceCollectionType =>
        SyntaxNames.Type(
            "Microsoft.Extensions.DependencyInjection",
            "IServiceCollection");
}
