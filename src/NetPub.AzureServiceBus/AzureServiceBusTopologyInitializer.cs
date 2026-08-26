using Azure.Messaging.ServiceBus.Administration;
using Microsoft.Extensions.Hosting;
using NetPub.AzureServiceBus.Configuration;

namespace NetPub.AzureServiceBus;

public sealed class AzureServiceBusTopologyInitializer(
    ServiceBusAdministrationClient serviceBusAdministrationClient,
    AzureServiceBusConfiguration configuration) : IHostedService
{
    private bool _isInitialized;

    public Task StartAsync(CancellationToken cancellationToken) =>
        InitializeAsync(cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken) =>
        Task.CompletedTask;

    private async Task InitializeAsync(CancellationToken cancellationToken)
    {
        if (_isInitialized)
        {
            return;
        }
        
        foreach (var queueConfiguration in configuration.QueueConfigurations)
        {
            if (!await serviceBusAdministrationClient.QueueExistsAsync(
                    queueConfiguration.Name,
                    cancellationToken))
            {
                await serviceBusAdministrationClient.CreateQueueAsync(
                    queueConfiguration,
                    cancellationToken);
            }
        }
        
        _isInitialized = true;
    }
}