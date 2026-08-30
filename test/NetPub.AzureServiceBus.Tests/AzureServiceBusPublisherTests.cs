using Azure.Messaging.ServiceBus;
using NetPub.AzureServiceBus.Configuration;
using NetPub.AzureServiceBus.Tests.Stubs;
using System.Text.Json;
using NetPub.Publishing;

namespace NetPub.AzureServiceBus.Tests;

public sealed class AzureServiceBusPublisherTests
{
    private const string ConnectionString =
        "Endpoint=sb://test.servicebus.windows.net/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=your_shared_access_key";

    [Fact]
    public async Task PublishAsync_ShouldUseQueueAssociatedWithMessageType()
    {
        var configuration = CreateConfiguration();
        await using var client = new RecordingServiceBusClient();
        var publisher = new Publisher(client, configuration, null, null);
        var message = new SampleMessage(
            "message-id",
            "test",
            new SamplePayload { Content = "payload" });

        IPublisher inferredPublisher = publisher;
        await inferredPublisher.PublishAsync(message);

        Assert.NotNull(client.Sender);
        Assert.Equal("sample-queue", client.Sender.QueueName);
        Assert.Equal(JsonSerializer.Serialize(message), client.Sender.SentMessage!.Body.ToString());
        Assert.True(client.Sender.Disposed);
    }

    [Fact]
    public async Task PublishAsync_ShouldPropagateCancellationToken()
    {
        var configuration = CreateConfiguration();
        await using var client = new RecordingServiceBusClient();
        var publisher = new Publisher(client, configuration, null, null);
        var cancellationToken = new CancellationTokenSource().Token;

        await publisher.PublishAsync<SampleMessage, SamplePayload>(
            new SampleMessage("message-id", "test", new SamplePayload()),
            cancellationToken);

        Assert.Equal(cancellationToken, client.Sender!.CancellationToken);
    }

    [Fact]
    public async Task PublishAsync_ShouldUseTopicAssociatedWithMessageType()
    {
        var configuration = CreateTopicConfiguration();
        await using var client = new RecordingServiceBusClient();
        var publisher = new Publisher(client, configuration, null, null);
        var message = new SampleMessage(
            "message-id",
            "test",
            new SamplePayload { Content = "payload" });

        IPublisher inferredPublisher = publisher;
        await inferredPublisher.PublishAsync(message);

        Assert.NotNull(client.Sender);
        Assert.Equal("sample-topic", client.Sender.TopicName);
        Assert.Equal(JsonSerializer.Serialize(message), client.Sender.SentMessage!.Body.ToString());
        Assert.True(client.Sender.Disposed);
    }

    [Fact]
    public async Task PublishAsync_ShouldRejectUnconfiguredMessageType()
    {
        await using var client = new RecordingServiceBusClient();
        var publisher = new Publisher(
            client,
            new AzureServiceBusConfiguration(),
            null,
            null);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => publisher.PublishAsync<SampleMessage, SamplePayload>(
                new SampleMessage("message-id", "test", new SamplePayload())).AsTask());

        Assert.Contains("No publisher is configured", exception.Message);
        Assert.Null(client.Sender);
    }

    [Fact]
    public async Task PublishAsync_ShouldRejectNullMessage()
    {
        await using var client = new RecordingServiceBusClient();
        var publisher = new Publisher(
            client,
            new AzureServiceBusConfiguration(),
            null,
            null);

        var exception = await Assert.ThrowsAsync<ArgumentNullException>(
            () => publisher.PublishAsync<SampleMessage, SamplePayload>(null!).AsTask());

        Assert.Equal("message", exception.ParamName);
    }

    private static AzureServiceBusConfiguration CreateConfiguration()
    {
        var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
        services.AddAzureServiceBus(
            ConnectionString,
            builder => builder.AddQueue<SampleMessage, SamplePayload>(
                options => options.Name = "sample-queue"));

        return services
            .Single(descriptor => descriptor.ServiceType == typeof(AzureServiceBusConfiguration))
            .ImplementationInstance as AzureServiceBusConfiguration
            ?? throw new InvalidOperationException("The Service Bus configuration was not registered.");
    }

    private static AzureServiceBusConfiguration CreateTopicConfiguration()
    {
        var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
        services.AddAzureServiceBus(
            ConnectionString,
            builder =>
            {
                builder.AddTopic<SampleMessage, SamplePayload>(
                    options => options.Name = "sample-topic");
                builder.AddTopicSubscriber<SampleMessage, SamplePayload, SampleSubscriber>();
            });

        return services
            .Single(descriptor => descriptor.ServiceType == typeof(AzureServiceBusConfiguration))
            .ImplementationInstance as AzureServiceBusConfiguration
            ?? throw new InvalidOperationException("The Service Bus configuration was not registered.");
    }

    private sealed class RecordingServiceBusClient : ServiceBusClient
    {
        public RecordingServiceBusClient() : base(ConnectionString)
        {
        }

        public RecordingServiceBusSender? Sender { get; private set; }

        public override ServiceBusSender CreateSender(string queueName)
        {
            Sender = new RecordingServiceBusSender(this, queueName);
            return Sender;
        }
    }

    private sealed class RecordingServiceBusSender(
        ServiceBusClient client,
        string queueName)
        : ServiceBusSender(client, queueName)
    {
        public string QueueName { get; } = queueName;

        public string TopicName => QueueName;

        public ServiceBusMessage? SentMessage { get; private set; }

        public CancellationToken CancellationToken { get; private set; }

        public bool Disposed { get; private set; }

        public override Task SendMessageAsync(
            ServiceBusMessage message,
            CancellationToken cancellationToken)
        {
            SentMessage = message;
            CancellationToken = cancellationToken;
            return Task.CompletedTask;
        }

        public override ValueTask DisposeAsync()
        {
            Disposed = true;
            return ValueTask.CompletedTask;
        }
    }
}
