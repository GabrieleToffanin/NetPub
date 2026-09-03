using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NetPub.Publishing;
using Testcontainers.RabbitMq;
using RabbitMqConfiguration = NetPub.RabbitMq.Configuration.RabbitMqConfiguration;

namespace NetPub.RabbitMq.IntegrationTests.Infrastructure;

/// <summary>
/// Starts a RabbitMQ broker once for the whole assembly and hosts a single application wired up
/// exclusively through the generated <c>AddNetPub</c> entry point.
/// </summary>
public sealed class RabbitMqFixture : IAsyncLifetime
{
    private const string RabbitMqImage = "rabbitmq:4-management-alpine";

    private readonly RabbitMqContainer _container = new RabbitMqBuilder(RabbitMqImage).Build();

    private IHost? _host;

    public MessageRecorder Recorder { get; } = new();

    public string ConnectionString => _container.GetConnectionString();

    public IServiceProvider Services =>
        _host?.Services
        ?? throw new InvalidOperationException("The NetPub host has not been started.");

    public IPublisher Publisher => Services.GetRequiredService<IPublisher>();

    public RabbitMqConfiguration Configuration =>
        Services.GetRequiredService<RabbitMqConfiguration>();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        _host = new HostBuilder()
            .ConfigureServices((_, services) =>
            {
                services.AddSingleton(Recorder);
                services.AddNetPub(ConnectionString);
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
            await _container.DisposeAsync();
        }
    }
}

[CollectionDefinition(Name)]
public sealed class RabbitMqCollection : ICollectionFixture<RabbitMqFixture>
{
    public const string Name = "RabbitMQ broker";
}