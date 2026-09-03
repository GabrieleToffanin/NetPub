using Microsoft.Extensions.DependencyInjection;
using NetPub.Contracts.Messaging;
using NetPub.RabbitMq.Configuration;
using NetPub.RabbitMq.IntegrationTests.Infrastructure;
using NetPub.RabbitMq.IntegrationTests.Messaging;

namespace NetPub.RabbitMq.IntegrationTests;

/// <summary>
/// The generated registration always runs the user supplied callback last, so anything the
/// generator cannot infer can still be configured by hand.
/// </summary>
[Collection(RabbitMqCollection.Name)]
public sealed class EscapeHatchTests(RabbitMqFixture fixture)
{
    private const string EscapeHatchQueueName = "netpub-escape-hatch";

    [Fact]
    public void AddNetPub_ShouldApplyManualRegistrationsOnTopOfGeneratedOnes()
    {
        var services = new ServiceCollection();
        services.AddSingleton(new MessageRecorder());
        services.AddNetPub(
            fixture.ConnectionString,
            builder => builder.AddQueue<EscapeHatchMessage>(
                options => options.Name = EscapeHatchQueueName));

        using var provider = services.BuildServiceProvider();
        var configuration = provider.GetRequiredService<RabbitMqConfiguration>();

        Assert.Equal(
            EscapeHatchQueueName,
            configuration.QueuesByMessageType[typeof(EscapeHatchMessage)].Name);
        Assert.Contains(
            typeof(OrderCreatedSubscriber),
            configuration.SubscriberConfigurations.Select(subscriber => subscriber.GetImplementationType()));
    }

    public record EscapeHatchMessage(string Id, string Source, string Payload)
        : Message<string>(Id, Source, Payload);
}