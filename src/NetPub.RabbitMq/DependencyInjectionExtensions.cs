using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NetPub.Publishing;
using NetPub.RabbitMq.Configuration;
using NetPub.RabbitMq.Publishing;
using NetPub.RabbitMq.Subscribing;
using RabbitMQ.Client;

namespace NetPub.RabbitMq;

public static class DependencyInjectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers RabbitMQ using an AMQP connection string such as
        /// <c>amqp://guest:guest@localhost:5672/</c>.
        /// </summary>
        public IServiceCollection AddRabbitMq(
            string connectionString,
            Action<RabbitMqConfigurationBuilder> configure)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

            return services.AddRabbitMq(
                new ConnectionFactory { Uri = new Uri(connectionString) },
                configure);
        }

        public IServiceCollection AddRabbitMq(
            IConnectionFactory connectionFactory,
            Action<RabbitMqConfigurationBuilder> configure)
        {
            ArgumentNullException.ThrowIfNull(connectionFactory);
            ArgumentNullException.ThrowIfNull(configure);

            var builder = new RabbitMqConfigurationBuilder();
            configure(builder);
            var configuration = builder.Build();

            services.AddSingleton(connectionFactory);
            services.AddSingleton(configuration);
            services.AddSingleton<RabbitMqConnectionAccessor>();

            // The initializer is registered first so the topology exists before consuming starts.
            services.AddHostedService<RabbitMqTopologyInitializer>();
            services.AddSingleton<RabbitMqMessageDispatcher>();
            services.AddSingleton<IRabbitMqMessageDispatcher>(static serviceProvider =>
                serviceProvider.GetRequiredService<RabbitMqMessageDispatcher>());
            services.AddSingleton<IHostedService>(static serviceProvider =>
                serviceProvider.GetRequiredService<RabbitMqMessageDispatcher>());

            services.AddPublishingProvider<RabbitMqPublishingProvider>();

            foreach (var subscriber in configuration.SubscriberConfigurations)
            {
                services.AddScoped(subscriber.GetServiceType(), subscriber.GetImplementationType());
            }

            return services;
        }
    }
}
