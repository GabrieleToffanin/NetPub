using Azure.Messaging.ServiceBus;
using Azure.Messaging.ServiceBus.Administration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NetPub.AzureServiceBus.Configuration;
using NetPub.AzureServiceBus.Publishing;
using NetPub.AzureServiceBus.Tests.Stubs;

namespace NetPub.AzureServiceBus.Tests;

public class DependencyInjectionExtensionsTest
{
    [Fact]
    public void AddAzureServiceBus_ShouldRegisterServices()
    {
        // Arrange
        IServiceCollection services = new ServiceCollection();
        const string connectionString = "Endpoint=sb://test.servicebus.windows.net/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=your_shared_access_key";

        // Act
        services.AddAzureServiceBus(
            connectionString, 
            builder => 
            {
                builder.AddQueue<SampleMessage, SamplePayload>(options =>
                {
                    options.Name = "SampleQueue";
                    options.DefaultMessageTimeToLive = TimeSpan.FromMinutes(1);
                    options.DeadLetteringOnMessageExpiration = true;
                    options.MaxDeliveryCount = 5;
                    options.RequiresDuplicateDetection = true;
                });
            });

        // Assert
        var configuration = services
            .Single(descriptor => descriptor.ServiceType == typeof(AzureServiceBusConfiguration))
            .ImplementationInstance as AzureServiceBusConfiguration;

        Assert.NotNull(configuration);
        Assert.True(configuration.QueueNamesByMessageType.TryGetValue(typeof(SampleMessage), out var queueName));
        Assert.Equal("SampleQueue", queueName);
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ServiceBusClient));
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IPublisher));
        Assert.Contains(
            services,
            descriptor => descriptor.ServiceType == typeof(IHostedService) &&
                          descriptor.ImplementationType == typeof(AzureServiceBusTopologyInitializer));
    }
}