using Azure.Messaging.ServiceBus;
using Azure.Messaging.ServiceBus.Administration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NetPub.AzureServiceBus.Configuration;
using NetPub.AzureServiceBus.Publishing;
using NetPub.AzureServiceBus.Subscribing;

namespace NetPub.AzureServiceBus;

public static class DependencyInjectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddAzureServiceBus(
            string connectionString,
            Action<AzureServiceBusConfigurationBuilder> configure) =>
            services.AddAzureServiceBus(connectionString, connectionString, configure);

        public IServiceCollection AddAzureServiceBus(
            string serviceBusConnectionString,
            string administrationConnectionString,
            Action<AzureServiceBusConfigurationBuilder> configure)
        {
            ArgumentNullException.ThrowIfNull(serviceBusConnectionString);
            ArgumentNullException.ThrowIfNull(administrationConnectionString);
            ArgumentNullException.ThrowIfNull(configure);

            services.AddSingleton(new ServiceBusAdministrationClient(administrationConnectionString));
            services.AddSingleton(new ServiceBusClient(serviceBusConnectionString));

            var azureServiceBusConfigurationBuilder =
                new AzureServiceBusConfigurationBuilder();
            
            configure(azureServiceBusConfigurationBuilder);
            
            var configuration = azureServiceBusConfigurationBuilder.Build();
            
            services.AddSingleton(configuration);
            services.AddSingleton<IPublisher, AzureServiceBusPublisher>();
            services.AddHostedService<AzureServiceBusTopologyInitializer>();
            services.AddSingleton<AzureServiceBusMessageDispatcher>();
            services.AddSingleton<IMessageDispatcher>(serviceProvider =>
                serviceProvider.GetRequiredService<AzureServiceBusMessageDispatcher>());
            services.AddSingleton<IHostedService>(serviceProvider =>
                serviceProvider.GetRequiredService<AzureServiceBusMessageDispatcher>());

            foreach (var subscriberConfiguration in configuration.SubscriberConfigurations)
            {
                services.AddScoped(
                    subscriberConfiguration.GetServiceType(),
                    subscriberConfiguration.GetImplementationType());
            }
            
            return services;
        }
    }
}