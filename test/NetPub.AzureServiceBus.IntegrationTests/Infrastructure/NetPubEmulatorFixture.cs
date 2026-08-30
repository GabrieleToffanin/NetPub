using Azure.Messaging.ServiceBus.Administration;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Networks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NetPub.AzureServiceBus.Configuration;
using NetPub.InMemory.Configuration;
using NetPub.Publishing;
using Testcontainers.MsSql;
using Testcontainers.ServiceBus;

namespace NetPub.AzureServiceBus.IntegrationTests.Infrastructure;

/// <summary>
/// Starts the Azure Service Bus emulator once for the whole assembly and hosts a single
/// application wired up exclusively through the generated <c>AddNetPub</c> entry point.
/// </summary>
public sealed class NetPubEmulatorFixture : IAsyncLifetime
{
    private const string ServiceBusImage =
        "mcr.microsoft.com/azure-messaging/servicebus-emulator:latest";

    private const string SqlImage =
        "mcr.microsoft.com/mssql/server:2022-CU14-ubuntu-22.04";

    private readonly INetwork _network;
    private readonly MsSqlContainer _sqlContainer;
    private readonly ServiceBusContainer _serviceBusContainer;

    private IHost? _host;

    public NetPubEmulatorFixture()
    {
        _network = new NetworkBuilder().Build();
        _sqlContainer = new MsSqlBuilder(SqlImage)
            .WithNetwork(_network)
            .WithNetworkAliases(ServiceBusBuilder.DatabaseNetworkAlias)
            .Build();
        _serviceBusContainer = new ServiceBusBuilder(ServiceBusImage)
            .WithAcceptLicenseAgreement(true)
            .WithMsSqlContainer(_network, _sqlContainer, ServiceBusBuilder.DatabaseNetworkAlias)
            .Build();
    }

    public MessageRecorder Recorder { get; } = new();

    public string ConnectionString => _serviceBusContainer.GetConnectionString();

    public string AdministrationConnectionString =>
        _serviceBusContainer.GetHttpConnectionString();

    public IServiceProvider Services =>
        _host?.Services
        ?? throw new InvalidOperationException("The NetPub host has not been started.");

    public IPublisher Publisher => Services.GetRequiredService<IPublisher>();

    public ServiceBusAdministrationClient Administration =>
        Services.GetRequiredService<ServiceBusAdministrationClient>();

    public AzureServiceBusConfiguration Configuration =>
        Services.GetRequiredService<AzureServiceBusConfiguration>();

    public InMemoryConfiguration InMemoryConfiguration =>
        Services.GetRequiredService<InMemoryConfiguration>();

    public async Task InitializeAsync()
    {
        await _serviceBusContainer.StartAsync();

        _host = new HostBuilder()
            .ConfigureServices((_, services) =>
            {
                services.AddSingleton(Recorder);
                services.AddNetPub(ConnectionString, AdministrationConnectionString);
            })
            .Build();

        await _host.StartAsync();
    }

    public async Task DisposeAsync()
    {
        try
        {
            if (_host is not null)
            {
                try
                {
                    await _host.StopAsync();
                }
                finally
                {
                    _host.Dispose();
                }
            }
        }
        finally
        {
            try
            {
                await _serviceBusContainer.DisposeAsync();
            }
            finally
            {
                try
                {
                    await _sqlContainer.DisposeAsync();
                }
                finally
                {
                    await _network.DisposeAsync();
                }
            }
        }
    }
}

[CollectionDefinition(Name)]
public sealed class NetPubEmulatorCollection : ICollectionFixture<NetPubEmulatorFixture>
{
    public const string Name = "NetPub emulator";
}
