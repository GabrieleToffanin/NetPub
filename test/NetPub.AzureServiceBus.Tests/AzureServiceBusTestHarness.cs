using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Networks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NetPub.AzureServiceBus.Subscribing;
using NetPub.AzureServiceBus.Tests.Stubs;
using Testcontainers.MsSql;
using Testcontainers.ServiceBus;

namespace NetPub.AzureServiceBus.Tests;

public sealed class AzureServiceBusTestHarness : IAsyncLifetime
{
    private const string ServiceBusImage =
        "mcr.microsoft.com/azure-messaging/servicebus-emulator:latest";

    private readonly INetwork _network;
    private readonly MsSqlContainer _sqlContainer;
    private readonly ServiceBusContainer _container;
    private readonly CapturedMessageStore _capturedMessages = new();
    private IHost? _host;

    public string QueueName { get; } = $"netpub-{Guid.NewGuid():N}";

    public AzureServiceBusTestHarness()
    {
        _network = new NetworkBuilder().Build();
        _sqlContainer = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-CU14-ubuntu-22.04")
            .WithNetwork(_network)
            .WithNetworkAliases(ServiceBusBuilder.DatabaseNetworkAlias)
            .Build();
        _container = new ServiceBusBuilder(ServiceBusImage)
            .WithAcceptLicenseAgreement(true)
            .WithMsSqlContainer(
                _network,
                _sqlContainer,
                ServiceBusBuilder.DatabaseNetworkAlias)
            .Build();
    }

    internal IServiceProvider Services =>
        _host?.Services
        ?? throw new InvalidOperationException("The Azure Service Bus host has not been started.");

    internal CapturedMessageStore CapturedMessages => _capturedMessages;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        _host = new HostBuilder()
            .ConfigureServices((_, services) =>
            {
                services.AddSingleton(_capturedMessages);
                services.AddAzureServiceBus(
                    _container.GetConnectionString(),
                    _container.GetHttpConnectionString(),
                    builder =>
                    {
                        builder.AddQueue<SampleMessage, SamplePayload>(
                            options => options.Name = QueueName);
                        builder.AddSubscriber<
                            SampleMessage,
                            SamplePayload,
                            CapturingSubscriber>();
                    });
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
                await _container.DisposeAsync();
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

internal sealed class CapturedMessageStore
{
    private readonly Lock _lock = new();
    private readonly Dictionary<string, TaskCompletionSource<SampleMessage>> _waiters = new();

    public Task<SampleMessage> WaitForAsync(string messageId, TimeSpan timeout)
    {
        var completionSource = new TaskCompletionSource<SampleMessage>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        lock (_lock)
        {
            if (!_waiters.TryAdd(messageId, completionSource))
            {
                throw new InvalidOperationException(
                    $"A message waiter already exists for message '{messageId}'.");
            }
        }

        return WaitForCoreAsync(messageId, completionSource, timeout);
    }

    public void Capture(SampleMessage message)
    {
        TaskCompletionSource<SampleMessage>? completionSource;
        lock (_lock)
        {
            _waiters.Remove(message.Id, out completionSource);
        }

        completionSource?.TrySetResult(message);
    }

    private async Task<SampleMessage> WaitForCoreAsync(
        string messageId,
        TaskCompletionSource<SampleMessage> completionSource,
        TimeSpan timeout)
    {
        try
        {
            return await completionSource.Task.WaitAsync(timeout);
        }
        finally
        {
            lock (_lock)
            {
                _waiters.Remove(messageId);
            }
        }
    }
}

internal sealed class CapturingSubscriber(CapturedMessageStore capturedMessages)
    : ISubscriber<SampleMessage, SamplePayload>
{
    public ValueTask HandleAsync(
        SampleMessage message,
        CancellationToken cancellationToken = default)
    {
        capturedMessages.Capture(message);
        return ValueTask.CompletedTask;
    }
}
