using Azure.Messaging.ServiceBus.Administration;
using NetPub.AzureServiceBus.Configuration;

namespace NetPub.AzureServiceBus;

public class AzureServiceBusTopologyInitializer(
    ServiceBusAdministrationClient serviceBusAdministrationClient,
    AzureServiceBusConfiguration configuration)
{
    private bool _isInitialized;

    private async ValueTask InitializeAsync()
    {
        if (_isInitialized)
        {
            return;
        }
        
        foreach (var queueConfiguration in configuration.QueueConfigurations)
        {
            if (!await serviceBusAdministrationClient.QueueExistsAsync(queueConfiguration.Name))
            {
                await serviceBusAdministrationClient.CreateQueueAsync(queueConfiguration);
            }
        }
        
        _isInitialized = true;
    }
}