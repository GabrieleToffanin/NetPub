using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NetPub.AzureServiceBus.IntegrationTests.Infrastructure;
using NetPub.AzureServiceBus.IntegrationTests.Messaging;

namespace NetPub.AzureServiceBus.IntegrationTests;

/// <summary>
/// The generated registration always runs the user supplied callback last, so anything the
/// generator cannot infer can still be configured by hand.
/// </summary>
[Collection(NetPubEmulatorCollection.Name)]
public sealed class EscapeHatchTests(NetPubEmulatorFixture fixture)
{
    private const string EscapeHatchQueueName = "netpub-escape-hatch";

    [Fact]
    public async Task AddNetPub_ShouldApplyManualRegistrationsOnTopOfGeneratedOnes()
    {
        var services = new ServiceCollection();
        services.AddSingleton(new MessageRecorder());
        services.AddNetPub(
            fixture.ConnectionString,
            fixture.AdministrationConnectionString,
            builder => builder.AddQueue<EscapeHatchMessage>(
                options => options.Name = EscapeHatchQueueName));

        await using var provider = services.BuildServiceProvider();

        var configuration = provider.GetRequiredService<Configuration.AzureServiceBusConfiguration>();
        Assert.Equal(
            EscapeHatchQueueName,
            configuration.QueueNamesByMessageType[typeof(EscapeHatchMessage)]);
        Assert.Contains(
            typeof(OrderCreatedSubscriber),
            configuration.SubscriberConfigurations.Select(
                subscriber => subscriber.GetImplementationType()));

        await InitializeTopologyAsync(provider);

        var administration =
            provider.GetRequiredService<Azure.Messaging.ServiceBus.Administration.ServiceBusAdministrationClient>();
        Assert.True(await administration.QueueExistsAsync(EscapeHatchQueueName));
    }

    private static async Task InitializeTopologyAsync(IServiceProvider provider)
    {
        var initializer = provider.GetServices<IHostedService>()
            .OfType<AzureServiceBusTopologyInitializer>()
            .Single();

        await initializer.StartAsync(CancellationToken.None);
    }
}
