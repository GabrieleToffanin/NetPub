using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.DependencyInjection;
using NetPub.AzureServiceBus.Configuration;
using NetPub.AzureServiceBus.Subscribing;
using NetPub.AzureServiceBus.Tests.Stubs;

namespace NetPub.AzureServiceBus.Tests;

public sealed class AzureServiceBusMessageDispatcherTests
{
    private const string ConnectionString =
        "Endpoint=sb://test.servicebus.windows.net/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=your_shared_access_key";

    [Fact]
    public async Task DispatchAsync_ShouldDeserializeMessageAndInvokeAllSubscribers()
    {
        var message = new SampleMessage("message-id", "test", new SamplePayload { Content = "payload" });
        var firstSubscriber = new RecordingSubscriber();
        var secondSubscriber = new RecordingSubscriber();
        var scopeFactory = new TestScopeFactory(firstSubscriber, secondSubscriber);

        await using var client = new ServiceBusClient(ConnectionString);
        var dispatcher = CreateDispatcher(client, scopeFactory);
        using var cancellationTokenSource = new CancellationTokenSource();

        await dispatcher.DispatchAsync<SampleMessage, SamplePayload>(
            CreateMessage(message),
            cancellationTokenSource.Token);

        Assert.Equal(message, firstSubscriber.ReceivedMessage);
        Assert.Equal(message, secondSubscriber.ReceivedMessage);
        Assert.Equal(cancellationTokenSource.Token, firstSubscriber.ReceivedCancellationToken);
        Assert.Equal(cancellationTokenSource.Token, secondSubscriber.ReceivedCancellationToken);
        Assert.Equal(1, scopeFactory.CreatedScopes);
        Assert.Equal(1, scopeFactory.DisposedScopes);
    }

    [Fact]
    public async Task DispatchAsync_ShouldRejectNullMessage()
    {
        await using var client = new ServiceBusClient(ConnectionString);
        var dispatcher = CreateDispatcher(client, new TestScopeFactory());

        var exception = await Assert.ThrowsAsync<ArgumentNullException>(
            () => dispatcher.DispatchAsync<SampleMessage, SamplePayload>(null!).AsTask());

        Assert.Equal("message", exception.ParamName);
    }

    [Fact]
    public async Task DispatchAsync_ShouldRejectInvalidJson()
    {
        await using var client = new ServiceBusClient(ConnectionString);
        var dispatcher = CreateDispatcher(client, new TestScopeFactory());
        var message = ServiceBusModelFactory.ServiceBusReceivedMessage(
            body: BinaryData.FromString("{invalid-json"));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => dispatcher.DispatchAsync<SampleMessage, SamplePayload>(message).AsTask());

        Assert.Contains("could not be deserialized", exception.Message);
        Assert.IsType<System.Text.Json.JsonException>(exception.InnerException);
    }

    [Fact]
    public async Task DispatchAsync_ShouldRejectNullDeserializedMessage()
    {
        await using var client = new ServiceBusClient(ConnectionString);
        var dispatcher = CreateDispatcher(client, new TestScopeFactory());
        var message = ServiceBusModelFactory.ServiceBusReceivedMessage(
            body: BinaryData.FromString("null"));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => dispatcher.DispatchAsync<SampleMessage, SamplePayload>(message).AsTask());

        Assert.Contains("deserialized to null", exception.Message);
    }

    [Fact]
    public async Task DispatchAsync_ShouldRejectMissingSubscriber()
    {
        await using var client = new ServiceBusClient(ConnectionString);
        var scopeFactory = new TestScopeFactory();
        var dispatcher = CreateDispatcher(client, scopeFactory);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => dispatcher.DispatchAsync<SampleMessage, SamplePayload>(
                CreateMessage(new SampleMessage("message-id", "test", new SamplePayload())),
                CancellationToken.None).AsTask());

        Assert.Contains("No subscriber is registered", exception.Message);
        Assert.Equal(1, scopeFactory.DisposedScopes);
    }

    [Fact]
    public async Task DispatchAsync_ShouldDisposeScopeWhenSubscriberFails()
    {
        await using var client = new ServiceBusClient(ConnectionString);
        var scopeFactory = new TestScopeFactory(new ThrowingSubscriber());
        var dispatcher = CreateDispatcher(client, scopeFactory);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => dispatcher.DispatchAsync<SampleMessage, SamplePayload>(
                CreateMessage(new SampleMessage("message-id", "test", new SamplePayload())),
                CancellationToken.None).AsTask());

        Assert.Equal("Subscriber failed.", exception.Message);
        Assert.Equal(1, scopeFactory.DisposedScopes);
    }

    [Fact]
    public async Task StartAsync_ShouldCreateOneProcessorPerMessageTypeAndUseConfiguredQueues()
    {
        var services = new ServiceCollection();
        services.AddAzureServiceBus(
            ConnectionString,
            builder =>
            {
                builder.AddQueue<SampleMessage, SamplePayload>(options => options.Name = "sample-queue");
                builder.AddQueueSubscriber<SampleMessage, SamplePayload, SampleSubscriber>();
                builder.AddQueueSubscriber<SampleMessage, SamplePayload, AlternateSampleSubscriber>();
                builder.AddQueue<SecondMessage, SecondPayload>(options => options.Name = "second-queue");
                builder.AddQueueSubscriber<SecondMessage, SecondPayload, SecondSubscriber>();
            });

        var configuration = services
            .Single(descriptor => descriptor.ServiceType == typeof(AzureServiceBusConfiguration))
            .ImplementationInstance as AzureServiceBusConfiguration;
        Assert.NotNull(configuration);

        await using var client = new RecordingServiceBusClient();
        var dispatcher = new AzureServiceBusMessageDispatcher(
            client,
            configuration,
            new TestScopeFactory());

        await dispatcher.StartAsync(CancellationToken.None);

        Assert.Equal(2, client.Processors.Count);
        Assert.Contains(client.Processors, processor => processor.QueueName == "sample-queue");
        Assert.Contains(client.Processors, processor => processor.QueueName == "second-queue");
        Assert.All(client.Processors, processor =>
        {
            Assert.True(processor.Started);
            Assert.False(processor.AutoCompleteMessages);
        });

        await dispatcher.StopAsync(CancellationToken.None);

        Assert.All(client.Processors, processor =>
        {
            Assert.True(processor.Stopped);
            Assert.True(processor.Closed);
        });
    }

    [Fact]
    public async Task StartAsync_ShouldConfigureTopicProcessorParallelism()
    {
        var services = new ServiceCollection();
        services.AddAzureServiceBus(
            ConnectionString,
            builder =>
            {
                builder.AddTopic<SampleMessage, SamplePayload>(
                    options => options.Name = "sample-topic");
                builder.AddTopicSubscriber<SampleMessage, SamplePayload, SampleSubscriber>(3);
            });

        var configuration = services
            .Single(descriptor => descriptor.ServiceType == typeof(AzureServiceBusConfiguration))
            .ImplementationInstance as AzureServiceBusConfiguration;
        Assert.NotNull(configuration);

        await using var client = new RecordingServiceBusClient();
        var dispatcher = new AzureServiceBusMessageDispatcher(
            client,
            configuration,
            new TestScopeFactory());

        await dispatcher.StartAsync(CancellationToken.None);

        var processor = Assert.Single(client.Processors);
        Assert.Equal("sample-topic", processor.TopicName);
        Assert.Equal("SampleMessage", processor.SubscriptionName);
        Assert.Equal(3, processor.MaxConcurrentCalls);
        Assert.True(processor.Started);
        Assert.False(processor.AutoCompleteMessages);

        await dispatcher.StopAsync(CancellationToken.None);

        Assert.All(client.Processors, processor =>
        {
            Assert.True(processor.Stopped);
            Assert.True(processor.Closed);
        });
    }

    [Fact]
    public async Task TopicProcessorCallback_ShouldDispatchToAllSubscribersOnTheTopic()
    {
        var services = new ServiceCollection();
        services.AddAzureServiceBus(
            ConnectionString,
            builder =>
            {
                builder.AddTopic<SampleMessage, SamplePayload>(
                    options => options.Name = "sample-topic");
                builder.AddTopicSubscriber<SampleMessage, SamplePayload, SampleSubscriber>();
                builder.AddTopicSubscriber<SampleMessage, SamplePayload, AlternateSampleSubscriber>();
            });

        var configuration = services
            .Single(descriptor => descriptor.ServiceType == typeof(AzureServiceBusConfiguration))
            .ImplementationInstance as AzureServiceBusConfiguration;
        Assert.NotNull(configuration);

        var firstSubscriber = new RecordingSubscriber();
        var secondSubscriber = new AlternateRecordingSubscriber();
        await using var client = new RecordingServiceBusClient();
        var dispatcher = new AzureServiceBusMessageDispatcher(
            client,
            configuration,
            new TestScopeFactory(firstSubscriber, secondSubscriber));

        await dispatcher.StartAsync(CancellationToken.None);

        var receivedMessage = new SampleMessage(
            "message-id",
            "test",
            new SamplePayload { Content = "payload" });
        var args = new TrackingProcessMessageEventArgs(
            CreateMessage(receivedMessage),
            CancellationToken.None);

        await client.Processors.Single().RaiseMessageAsync(args);

        Assert.Equal(receivedMessage, firstSubscriber.ReceivedMessage);
        Assert.Equal(receivedMessage, secondSubscriber.ReceivedMessage);
        Assert.Equal(1, args.CompleteCalls);
        Assert.Equal(0, args.AbandonCalls);

        await dispatcher.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ProcessorCallback_ShouldCompleteMessageAfterSuccessfulDispatch()
    {
        var services = new ServiceCollection();
        services.AddAzureServiceBus(
            ConnectionString,
            builder =>
            {
                builder.AddQueue<SampleMessage, SamplePayload>(options => options.Name = "sample-queue");
                builder.AddQueueSubscriber<SampleMessage, SamplePayload, SampleSubscriber>();
            });

        var configuration = services
            .Single(descriptor => descriptor.ServiceType == typeof(AzureServiceBusConfiguration))
            .ImplementationInstance as AzureServiceBusConfiguration;
        Assert.NotNull(configuration);

        var subscriber = new RecordingSubscriber();
        await using var client = new RecordingServiceBusClient();
        var dispatcher = new AzureServiceBusMessageDispatcher(
            client,
            configuration,
            new TestScopeFactory(subscriber));

        await dispatcher.StartAsync(CancellationToken.None);

        var receivedMessage = new SampleMessage("message-id", "test", new SamplePayload { Content = "payload" });
        using var cancellationTokenSource = new CancellationTokenSource();
        var args = new TrackingProcessMessageEventArgs(
            CreateMessage(receivedMessage),
            cancellationTokenSource.Token);

        await client.Processors.Single().RaiseMessageAsync(args);

        Assert.Equal(receivedMessage, subscriber.ReceivedMessage);
        Assert.Equal(1, args.CompleteCalls);
        Assert.Equal(0, args.AbandonCalls);
        Assert.Equal(cancellationTokenSource.Token, args.CompleteCancellationToken);
        Assert.Equal(cancellationTokenSource.Token, subscriber.ReceivedCancellationToken);

        await dispatcher.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ProcessorCallback_ShouldAbandonMessageAndRethrowWhenDispatchFails()
    {
        var services = new ServiceCollection();
        services.AddAzureServiceBus(
            ConnectionString,
            builder =>
            {
                builder.AddQueue<SampleMessage, SamplePayload>(options => options.Name = "sample-queue");
                builder.AddQueueSubscriber<SampleMessage, SamplePayload, SampleSubscriber>();
            });

        var configuration = services
            .Single(descriptor => descriptor.ServiceType == typeof(AzureServiceBusConfiguration))
            .ImplementationInstance as AzureServiceBusConfiguration;
        Assert.NotNull(configuration);

        await using var client = new RecordingServiceBusClient();
        var dispatcher = new AzureServiceBusMessageDispatcher(
            client,
            configuration,
            new TestScopeFactory(new ThrowingSubscriber()));

        await dispatcher.StartAsync(CancellationToken.None);

        var args = new TrackingProcessMessageEventArgs(
            CreateMessage(new SampleMessage("message-id", "test", new SamplePayload())),
            CancellationToken.None);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => client.Processors.Single().RaiseMessageAsync(args));

        Assert.Equal("Subscriber failed.", exception.Message);
        Assert.Equal(0, args.CompleteCalls);
        Assert.Equal(1, args.AbandonCalls);
        Assert.Equal(args.CancellationToken, args.AbandonCancellationToken);

        await dispatcher.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ProcessorCallback_ShouldRetryAndDeadLetterWhenRetryPolicyIsExhausted()
    {
        var services = new ServiceCollection();
        services.AddAzureServiceBus(
            ConnectionString,
            builder =>
            {
                builder.AddQueue<SampleMessage, SamplePayload>(options => options.Name = "sample-queue");
                builder.AddQueueSubscriber<SampleMessage, SamplePayload, RetryingThrowingSubscriber>();
            });

        var configuration = services
            .Single(descriptor => descriptor.ServiceType == typeof(AzureServiceBusConfiguration))
            .ImplementationInstance as AzureServiceBusConfiguration;
        Assert.NotNull(configuration);
        Assert.Equal(3, configuration.RetryPoliciesBySubscriberType[typeof(RetryingThrowingSubscriber)].MaxAttempts);

        var subscriber = new RetryingThrowingSubscriber();
        await using var client = new RecordingServiceBusClient();
        var dispatcher = new AzureServiceBusMessageDispatcher(
            client,
            configuration,
            new TestScopeFactory(subscriber));

        await dispatcher.StartAsync(CancellationToken.None);

        var args = new TrackingProcessMessageEventArgs(
            CreateMessage(new SampleMessage("message-id", "test", new SamplePayload())),
            CancellationToken.None);

        await client.Processors.Single().RaiseMessageAsync(args);

        Assert.Equal(3, subscriber.Attempts);
        Assert.Equal(0, args.CompleteCalls);
        Assert.Equal(0, args.AbandonCalls);
        Assert.Equal(1, args.DeadLetterCalls);
        Assert.Equal("RetryExhausted", args.DeadLetterReason);
        Assert.Equal("Subscriber failed.", args.DeadLetterDescription);

        await dispatcher.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ProcessorCallback_ShouldCompleteMessageWhenRetrySucceeds()
    {
        var services = new ServiceCollection();
        services.AddAzureServiceBus(
            ConnectionString,
            builder =>
            {
                builder.AddQueue<SampleMessage, SamplePayload>(options => options.Name = "sample-queue");
                builder.AddQueueSubscriber<SampleMessage, SamplePayload, RetryingThrowingSubscriber>();
            });

        var configuration = services
            .Single(descriptor => descriptor.ServiceType == typeof(AzureServiceBusConfiguration))
            .ImplementationInstance as AzureServiceBusConfiguration;
        Assert.NotNull(configuration);

        var subscriber = new RetryingThrowingSubscriber { FailuresBeforeSuccess = 2 };
        await using var client = new RecordingServiceBusClient();
        var dispatcher = new AzureServiceBusMessageDispatcher(
            client,
            configuration,
            new TestScopeFactory(subscriber));

        await dispatcher.StartAsync(CancellationToken.None);

        var args = new TrackingProcessMessageEventArgs(
            CreateMessage(new SampleMessage("message-id", "test", new SamplePayload())),
            CancellationToken.None);

        await client.Processors.Single().RaiseMessageAsync(args);

        Assert.Equal(3, subscriber.Attempts);
        Assert.Equal(1, args.CompleteCalls);
        Assert.Equal(0, args.DeadLetterCalls);

        await dispatcher.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task StartAsync_ShouldConfigureQueueProcessorParallelismFromSubscriberCount()
    {
        var services = new ServiceCollection();
        services.AddAzureServiceBus(
            ConnectionString,
            builder =>
            {
                builder.AddQueue<SampleMessage, SamplePayload>(options => options.Name = "sample-queue");
                builder.AddQueueSubscriber<SampleMessage, SamplePayload, SampleSubscriber>(4);
            });

        var configuration = services
            .Single(descriptor => descriptor.ServiceType == typeof(AzureServiceBusConfiguration))
            .ImplementationInstance as AzureServiceBusConfiguration;
        Assert.NotNull(configuration);

        await using var client = new RecordingServiceBusClient();
        var dispatcher = new AzureServiceBusMessageDispatcher(client, configuration, new TestScopeFactory());

        await dispatcher.StartAsync(CancellationToken.None);

        var processor = Assert.Single(client.Processors);
        Assert.Equal(4, processor.MaxConcurrentCalls);
        Assert.Equal(4, processor.PrefetchCount);

        await dispatcher.StopAsync(CancellationToken.None);
    }

    private static AzureServiceBusMessageDispatcher CreateDispatcher(
        ServiceBusClient client,
        TestScopeFactory scopeFactory) =>
        new(client, new AzureServiceBusConfiguration(), scopeFactory);

    private static ServiceBusReceivedMessage CreateMessage(SampleMessage message) =>
        ServiceBusModelFactory.ServiceBusReceivedMessage(
            body: BinaryData.FromObjectAsJson(message));

    private sealed class RecordingSubscriber : ISubscriber<SampleMessage, SamplePayload>
    {
        public SampleMessage? ReceivedMessage { get; private set; }

        public CancellationToken ReceivedCancellationToken { get; private set; }

        public ValueTask HandleAsync(
            SampleMessage message,
            CancellationToken cancellationToken = default)
        {
            ReceivedMessage = message;
            ReceivedCancellationToken = cancellationToken;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class AlternateRecordingSubscriber
        : ISubscriber<SampleMessage, SamplePayload>
    {
        public SampleMessage? ReceivedMessage { get; private set; }

        public ValueTask HandleAsync(
            SampleMessage message,
            CancellationToken cancellationToken = default)
        {
            ReceivedMessage = message;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class ThrowingSubscriber : ISubscriber<SampleMessage, SamplePayload>
    {
        public ValueTask HandleAsync(
            SampleMessage message,
            CancellationToken cancellationToken = default) =>
            ValueTask.FromException(new InvalidOperationException("Subscriber failed."));
    }

    private sealed class RetryingThrowingSubscriber : ISubscriber<SampleMessage, SamplePayload>
    {
        public int FailuresBeforeSuccess { get; init; } = int.MaxValue;

        public int Attempts { get; private set; }

        public static NetPub.Contracts.Resilience.RetryPolicy? GetRetryPolicy() =>
            new(3, TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(2));

        public ValueTask HandleAsync(
            SampleMessage message,
            CancellationToken cancellationToken = default) =>
            ++Attempts <= FailuresBeforeSuccess
                ? ValueTask.FromException(new InvalidOperationException("Subscriber failed."))
                : ValueTask.CompletedTask;
    }

    private sealed class TestScopeFactory(
        params ISubscriber<SampleMessage, SamplePayload>[] subscribers) : IServiceScopeFactory
    {
        public int CreatedScopes { get; private set; }

        public int DisposedScopes { get; private set; }

        public IServiceScope CreateScope()
        {
            CreatedScopes++;
            return new TestScope(
                new TestServiceProvider(subscribers),
                () => DisposedScopes++);
        }
    }

    private sealed class TestScope(IServiceProvider serviceProvider, Action onDispose) : IServiceScope
    {
        public IServiceProvider ServiceProvider { get; } = serviceProvider;

        public void Dispose() => onDispose();
    }

    private sealed class TestServiceProvider(
        IReadOnlyCollection<ISubscriber<SampleMessage, SamplePayload>> subscribers)
        : IServiceProvider
    {
        public object? GetService(Type serviceType) =>
            serviceType == typeof(IEnumerable<ISubscriber<SampleMessage, SamplePayload>>)
                ? subscribers
                : null;
    }

    private sealed class RecordingServiceBusClient : ServiceBusClient
    {
        public IList<RecordingServiceBusProcessor> Processors { get; } =
            new List<RecordingServiceBusProcessor>();

        public RecordingServiceBusClient() : base(ConnectionString)
        {
        }

        public override ServiceBusProcessor CreateProcessor(
            string queueName,
            ServiceBusProcessorOptions? options)
        {
            var processor = new RecordingServiceBusProcessor(
                this,
                queueName,
                options ?? new ServiceBusProcessorOptions());
            Processors.Add(processor);
            return processor;
        }

        public override ServiceBusProcessor CreateProcessor(
            string topicName,
            string subscriptionName,
            ServiceBusProcessorOptions? options)
        {
            var processor = new RecordingServiceBusProcessor(
                this,
                topicName,
                subscriptionName,
                options ?? new ServiceBusProcessorOptions());
            Processors.Add(processor);
            return processor;
        }
    }

    private sealed class RecordingServiceBusProcessor : ServiceBusProcessor
    {
        public RecordingServiceBusProcessor(
            ServiceBusClient client,
            string queueName,
            ServiceBusProcessorOptions options)
            : base(client, queueName, options)
        {
            QueueName = queueName;
        }

        public RecordingServiceBusProcessor(
            ServiceBusClient client,
            string topicName,
            string subscriptionName,
            ServiceBusProcessorOptions options)
            : base(client, topicName, subscriptionName, options)
        {
            TopicName = topicName;
            SubscriptionName = subscriptionName;
        }

        public string? QueueName { get; }

        public string? TopicName { get; }

        public string? SubscriptionName { get; }

        public bool Started { get; private set; }

        public bool Stopped { get; private set; }

        public bool Closed { get; private set; }

        public override Task StartProcessingAsync(CancellationToken cancellationToken = default)
        {
            Started = true;
            return Task.CompletedTask;
        }

        public override Task StopProcessingAsync(CancellationToken cancellationToken = default)
        {
            Stopped = true;
            return Task.CompletedTask;
        }

        public override Task CloseAsync(CancellationToken cancellationToken = default)
        {
            Closed = true;
            return Task.CompletedTask;
        }

        public Task RaiseMessageAsync(ProcessMessageEventArgs args) =>
            OnProcessMessageAsync(args);
    }

    private sealed class TrackingProcessMessageEventArgs(
        ServiceBusReceivedMessage message,
        CancellationToken cancellationToken)
        : ProcessMessageEventArgs(message, null!, cancellationToken)
    {
        public int CompleteCalls { get; private set; }

        public int AbandonCalls { get; private set; }

        public int DeadLetterCalls { get; private set; }

        public string? DeadLetterReason { get; private set; }

        public string? DeadLetterDescription { get; private set; }

        public CancellationToken CompleteCancellationToken { get; private set; }

        public CancellationToken AbandonCancellationToken { get; private set; }

        public override Task CompleteMessageAsync(
            ServiceBusReceivedMessage message,
            CancellationToken cancellationToken)
        {
            CompleteCalls++;
            CompleteCancellationToken = cancellationToken;
            return Task.CompletedTask;
        }

        public override Task AbandonMessageAsync(
            ServiceBusReceivedMessage message,
            IDictionary<string, object>? propertiesToModify,
            CancellationToken cancellationToken)
        {
            AbandonCalls++;
            AbandonCancellationToken = cancellationToken;
            return Task.CompletedTask;
        }

        public override Task DeadLetterMessageAsync(
            ServiceBusReceivedMessage message,
            string deadLetterReason,
            string? deadLetterErrorDescription,
            CancellationToken cancellationToken)
        {
            DeadLetterCalls++;
            DeadLetterReason = deadLetterReason;
            DeadLetterDescription = deadLetterErrorDescription;
            return Task.CompletedTask;
        }
    }

    private sealed record AlternateSampleSubscriber : ISubscriber<SampleMessage, SamplePayload>
    {
        public ValueTask HandleAsync(
            SampleMessage message,
            CancellationToken cancellationToken = default) =>
            ValueTask.CompletedTask;
    }

    private sealed record SecondMessage(
        string Id,
        string Source,
        SecondPayload Payload)
        : NetPub.Contracts.Messaging.Message<SecondPayload>(Id, Source, Payload);

    private sealed record SecondPayload
    {
        public string Content { get; set; } = string.Empty;
    }

    private sealed class SecondSubscriber : ISubscriber<SecondMessage, SecondPayload>
    {
        public ValueTask HandleAsync(
            SecondMessage message,
            CancellationToken cancellationToken = default) =>
            ValueTask.CompletedTask;
    }
}
