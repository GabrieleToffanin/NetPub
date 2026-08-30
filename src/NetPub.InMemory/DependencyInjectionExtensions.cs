using Microsoft.Extensions.DependencyInjection;
using NetPub.InMemory.Configuration;
using NetPub.InMemory.Subscribing;

namespace NetPub.InMemory;

public static class DependencyInjectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddInMemory() =>
            services.AddInMemory(static _ => { });

        public IServiceCollection AddInMemory(
            Action<InMemoryConfigurationBuilder> configure)
        {
            ArgumentNullException.ThrowIfNull(configure);

            var builder = new InMemoryConfigurationBuilder();
            configure(builder);

            var configuration = builder.Build();
            services.AddSingleton(configuration);
            services.AddSingleton<InMemoryMessageDispatcher>();
            services.AddSingleton<IInMemoryMessageDispatcher>(serviceProvider =>
                serviceProvider.GetRequiredService<InMemoryMessageDispatcher>());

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
