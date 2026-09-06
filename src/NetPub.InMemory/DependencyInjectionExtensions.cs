using Microsoft.Extensions.DependencyInjection;
using NetPub.InMemory.Configuration;
using NetPub.InMemory.Publishing;
using NetPub.InMemory.Subscribing;
using NetPub.Publishing;

namespace NetPub.InMemory;

public static class DependencyInjectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddInMemory() =>
            services.AddInMemory(static _ => { });

        public IServiceCollection AddInMemory(Action<InMemoryConfigurationBuilder> configure)
        {
            ArgumentNullException.ThrowIfNull(configure);

            var builder = new InMemoryConfigurationBuilder();
            configure(builder);
            var configuration = builder.Build();

            services.AddSingleton(configuration);
            services.AddSingleton<InMemoryMessageDispatcher>();
            services.AddSingleton<IInMemoryMessageDispatcher>(static serviceProvider =>
                serviceProvider.GetRequiredService<InMemoryMessageDispatcher>());
            services.AddPublishingProvider<InMemoryPublishingProvider>();
            services.AddSendingProvider<InMemorySendingProvider>();

            foreach (var subscriber in configuration.SubscriberConfigurations)
            {
                services.AddScoped(subscriber.GetServiceType(), subscriber.GetImplementationType());
            }

            return services;
        }
    }
}