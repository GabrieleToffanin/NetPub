using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.DependencyInjection;
using NetPub.AzureServiceBus.Configuration;
using NetPub.AzureServiceBus.Publishing;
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
        await using var client = new RecordingServiceBusClient();
        await using var provider = new AzureServiceBusPublishingProvider(client, CreateConfiguration());
        var publisher = CreatePublisher(provider);
        var message = new SampleMessage(
            "message-id",
            "test",
            new SamplePayload { Content = "payload" });

        await publisher.PublishAsync(message);

        Assert.NotNull(client.Sender);
        Assert.Equal("sample-queue", client.Sender.QueueName);
        Assert.Equal(JsonSerializer.Serialize(message), client.Sender.SentMessage!.Body.ToString());
        Assert.Equal("application/json", client.Sender.SentMessage.ContentType);
    }

    [Fact]
    public async Task PublishAsync_ShouldStampTransportMetadata()
    {
        await using var client = new RecordingServiceBusClient();
        await using var provider = new AzureServiceBusPublishingProvider(client, CreateConfiguration());
        var publisher = CreatePublisher(provider);

        await publisher.PublishAsync(new SampleMessage("message-id", "orders-api", new SamplePayload()));

        var sent = client.Sender!.SentMessage!;
        Assert.Equal("message-id", sent.MessageId);
        Assert.Equal("message-id", sent.CorrelationId);
        Assert.Equal(nameof(SampleMessage), sent.Subject);
        Assert.Equal("orders-api", sent.ApplicationProperties["netpub.source"]);
    }

    [Fact]
    public async Task PublishAsync_ShouldReuseSenderAcrossPublications()
    {
        await using var client = new RecordingServiceBusClient();
        await using var provider = new AzureServiceBusPublishingProvider(client, CreateConfiguration());
        var publisher = CreatePublisher(provider);

        await publisher.PublishAsync(new SampleMessage("first", "test", new SamplePayload()));
        await publisher.PublishAsync(new SampleMessage("second", "test", new SamplePayload()));

        Assert.Equal(1, client.CreatedSenders);
    }

    [Fact]
    public async Task DisposeAsync_ShouldDisposeCachedSenders()
    {
        await using var client = new RecordingServiceBusClient();
        var provider = new AzureServiceBusPublishingProvider(client, CreateConfiguration());
        await CreatePublisher(provider)
            .PublishAsync(new SampleMessage("message-id", "test", new SamplePayload()));

        await provider.DisposeAsync();

        Assert.True(client.Sender!.Disposed);
    }

    [Fact]
    public async Task PublishAsync_ShouldPropagateCancellationToken()
    {
        await using var client = new RecordingServiceBusClient();
        await using var provider = new AzureServiceBusPublishingProvider(client, CreateConfiguration());
        var publisher = CreatePublisher(provider);
        var cancellationToken = new CancellationTokenSource().Token;

        await publisher.PublishAsync<SampleMessage, SamplePayload>(
            new SampleMessage("message-id", "test", new SamplePayload()),
            cancellationToken);

        Assert.Equal(cancellationToken, client.Sender!.CancellationToken);
    }

    [Fact]
    public async Task PublishAsync_ShouldUseTopicAssociatedWithMessageType()
    {
        await using var client = new RecordingServiceBusClient();
        await using var provider = new AzureServiceBusPublishingProvider(client, CreateTopicConfiguration());
        var publisher = CreatePublisher(provider);
        var message = new SampleMessage(
            "message-id",
            "test",
            new SamplePayload { Content = "payload" });

        await publisher.PublishAsync(message);

        Assert.NotNull(client.Sender);
        Assert.Equal("sample-topic", client.Sender.TopicName);
        Assert.Equal(JsonSerializer.Serialize(message), client.Sender.SentMessage!.Body.ToString());
    }

    [Fact]
    public async Task PublishAsync_ShouldRejectUnconfiguredMessageType()
    {
        await using var client = new RecordingServiceBusClient();
        await using var provider = new AzureServiceBusPublishingProvider(client, new AzureServiceBusConfiguration());
        var publisher = CreatePublisher(provider);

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
        await using var provider = new AzureServiceBusPublishingProvider(client, new AzureServiceBusConfiguration());
        var publisher = CreatePublisher(provider);

        var exception = await Assert.ThrowsAsync<ArgumentNullException>(
            () => publisher.PublishAsync<SampleMessage, SamplePayload>(null!).AsTask());

        Assert.Equal("message", exception.ParamName);
    }

    [Fact]
    public void AddAzureServiceBus_ShouldRegisterPublisherAndProvider()
    {
        var services = new ServiceCollection();

        services.AddAzureServiceBus(
            ConnectionString,
            builder => builder.AddQueue<SampleMessage, SamplePayload>(static _ => { }));

        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IPublisher));
        Assert.Contains(
            services,
            descriptor =>
                descriptor.ServiceType == typeof(IPublishingProvider) &&
                descriptor.ImplementationType == typeof(AzureServiceBusPublishingProvider));
    }

    private static IPublisher CreatePublisher(IPublishingProvider provider) =>
        new Publisher([provider]);

    private static AzureServiceBusConfiguration CreateConfiguration()
    {
        var services = new ServiceCollection();
        services.AddAzureServiceBus(
            ConnectionString,
            builder => builder.AddQueue<SampleMessage, SamplePayload>(
                options => options.Name = "sample-queue"));

        return GetConfiguration(services);
    }

    private static AzureServiceBusConfiguration CreateTopicConfiguration()
    {
        var services = new ServiceCollection();
        services.AddAzureServiceBus(
            ConnectionString,
            builder =>
            {
                builder.AddTopic<SampleMessage, SamplePayload>(
                    options => options.Name = "sample-topic");
                builder.AddTopicSubscriber<SampleMessage, SamplePayload, SampleSubscriber>();
            });

        return GetConfiguration(services);
    }

    private static AzureServiceBusConfiguration GetConfiguration(IServiceCollection services) =>
        services
            .Single(descriptor => descriptor.ServiceType == typeof(AzureServiceBusConfiguration))
            .ImplementationInstance as AzureServiceBusConfiguration
        ?? throw new InvalidOperationException("The Service Bus configuration was not registered.");

    private sealed class RecordingServiceBusClient : ServiceBusClient
    {
        public RecordingServiceBusClient() : base(ConnectionString)
        {
        }

        public RecordingServiceBusSender? Sender { get; private set; }

        public int CreatedSenders { get; private set; }

        public override ServiceBusSender CreateSender(string queueName)
        {
            CreatedSenders++;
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