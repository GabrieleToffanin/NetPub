using Azure.Messaging.ServiceBus;
using Azure.Messaging.ServiceBus.Administration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NetPub.AzureServiceBus.Configuration;
using NetPub.AzureServiceBus.Publishing;
using NetPub.AzureServiceBus.Subscribing;
using NetPub.Publishing;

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
            string connectionString,
            string administrationConnectionString,
            Action<AzureServiceBusConfigurationBuilder> configure)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
            ArgumentException.ThrowIfNullOrWhiteSpace(administrationConnectionString);
            ArgumentNullException.ThrowIfNull(configure);

            var builder = new AzureServiceBusConfigurationBuilder();
            configure(builder);
            var configuration = builder.Build();

            services.AddSingleton(new ServiceBusAdministrationClient(administrationConnectionString));
            services.AddSingleton(new ServiceBusClient(connectionString));
            services.AddSingleton(configuration);

            // The initializer is registered first so the topology exists before processing starts.
            services.AddHostedService<AzureServiceBusTopologyInitializer>();
            services.AddSingleton<AzureServiceBusMessageDispatcher>();
            services.AddSingleton<IMessageDispatcher>(static serviceProvider =>
                serviceProvider.GetRequiredService<AzureServiceBusMessageDispatcher>());
            services.AddSingleton<IHostedService>(static serviceProvider =>
                serviceProvider.GetRequiredService<AzureServiceBusMessageDispatcher>());

            services.AddPublishingProvider<AzureServiceBusPublishingProvider>();

            foreach (var subscriber in configuration.SubscriberConfigurations)
            {
                services.AddScoped(subscriber.GetServiceType(), subscriber.GetImplementationType());
            }

            return services;
        }
    }
}