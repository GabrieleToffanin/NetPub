using Azure.Messaging.ServiceBus;
using Azure.Messaging.ServiceBus.Administration;
using Microsoft.Extensions.DependencyInjection;
using NetPub.AzureServiceBus.Configuration;
using NetPub.AzureServiceBus.Publishing;

namespace NetPub.AzureServiceBus;

public static class DependencyInjectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddAzureServiceBus(
            string connectionString,
            Action<AzureServiceBusConfigurationBuilder> configure)
        {
            services.AddSingleton(new ServiceBusAdministrationClient(connectionString));
            services.AddSingleton(new ServiceBusClient(connectionString));

            var azureServiceBusConfigurationBuilder =
                new AzureServiceBusConfigurationBuilder();
            
            configure(azureServiceBusConfigurationBuilder);
            
            var configuration = azureServiceBusConfigurationBuilder.Build();
            
            services.AddSingleton(configuration);
            services.AddSingleton<IPublisher, AzureServiceBusPublisher>();
            services.AddHostedService<AzureServiceBusTopologyInitializer>();
            
            return services;
        }
    }
}