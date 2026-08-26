using Azure.Messaging.ServiceBus.Administration;
using Microsoft.Extensions.DependencyInjection;
using NetPub.AzureServiceBus.Publishing;
using NetPub.AzureServiceBus.Tests.Stubs;

namespace NetPub.AzureServiceBus.Tests;

[Trait("Category", "Integration")]
public sealed class AzureServiceBusIntegrationTests
    : IClassFixture<AzureServiceBusTestHarness>
{
    private readonly AzureServiceBusTestHarness _harness;

    public AzureServiceBusIntegrationTests(AzureServiceBusTestHarness harness)
    {
        _harness = harness;
    }

    [Fact]
    public async Task Host_ShouldCreateConfiguredQueue()
    {
        var administrationClient =
            _harness.Services.GetRequiredService<ServiceBusAdministrationClient>();

        Assert.True(await administrationClient.QueueExistsAsync(_harness.QueueName));
    }

    [Fact]
    public async Task Publisher_ShouldDeliverMessageToRegisteredSubscriber()
    {
        var message = new SampleMessage(
            Guid.NewGuid().ToString("N"),
            "integration-test",
            new SamplePayload { Content = "payload" });
        var receivedMessageTask =
            _harness.CapturedMessages.WaitForAsync(message.Id, TimeSpan.FromSeconds(30));
        var publisher = _harness.Services.GetRequiredService<IPublisher>();

        await publisher.PublishAsync<SampleMessage, SamplePayload>(message);

        var receivedMessage = await receivedMessageTask;

        Assert.Equal(message, receivedMessage);
    }
}
