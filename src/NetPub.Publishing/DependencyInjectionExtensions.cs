using Microsoft.Extensions.DependencyInjection;

namespace NetPub.Publishing;

public static class DependencyInjectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddPublisher()
        {
            services.AddSingleton<IPublisher, Publisher>();

            return services;
        }
    }
}
