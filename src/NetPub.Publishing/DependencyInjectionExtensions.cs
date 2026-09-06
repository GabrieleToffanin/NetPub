using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace NetPub.Publishing;

public static class DependencyInjectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers <see cref="IPublisher"/>. Providers call this themselves, so it only has to be
        /// invoked by hand when no provider is registered.
        /// </summary>
        public IServiceCollection AddPublisher()
        {
            services.TryAddSingleton<IPublisher, Publisher>();

            return services;
        }

        /// <summary>
        /// Registers a provider and makes sure <see cref="IPublisher"/> is available.
        /// </summary>
        public IServiceCollection AddPublishingProvider<
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TProvider>()
            where TProvider : class, IPublishingProvider
        {
            services.TryAddEnumerable(
                ServiceDescriptor.Singleton<IPublishingProvider, TProvider>());

            return services.AddPublisher();
        }

        /// <summary>
        /// Registers <see cref="ISender"/>. Providers call this themselves, so it only has to be
        /// invoked by hand when no provider is registered.
        /// </summary>
        public IServiceCollection AddSender()
        {
            services.TryAddSingleton<ISender, Sender>();

            return services;
        }

        /// <summary>
        /// Registers a request/response provider and makes sure <see cref="ISender"/> is available.
        /// </summary>
        public IServiceCollection AddSendingProvider<
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TProvider>()
            where TProvider : class, ISendingProvider
        {
            services.TryAddEnumerable(
                ServiceDescriptor.Singleton<ISendingProvider, TProvider>());

            return services.AddSender();
        }
    }
}