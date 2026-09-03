using Microsoft.Extensions.DependencyInjection;
using NetPub.AzureServiceBus.Configuration;
using NetPub.AzureServiceBus.Tests.Stubs;

namespace NetPub.AzureServiceBus.Tests;

/// <summary>
/// Covers the deferred defaults generated modules rely on to share message types across assemblies.
/// </summary>
public sealed class AzureServiceBusEnsureEntityTests
{
    private const string ConnectionString =
        "Endpoint=sb://test.servicebus.windows.net/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=your_shared_access_key";

    [Fact]
    public void EnsureQueue_ShouldRegisterQueueNamedAfterMessage()
    {
        var configuration = Build(builder => builder.EnsureQueue<SampleMessage>());

        Assert.Equal(nameof(SampleMessage), configuration.QueueNamesByMessageType[typeof(SampleMessage)]);
    }

    [Fact]
    public void EnsureQueue_ShouldBeIdempotent()
    {
        var configuration = Build(builder =>
        {
            builder.EnsureQueue<SampleMessage>();
            builder.EnsureQueue<SampleMessage>();
        });

        Assert.Single(configuration.QueueConfigurations);
    }

    [Fact]
    public void EnsureQueue_ShouldYieldToExplicitQueueRegardlessOfOrder()
    {
        var configuration = Build(builder =>
        {
            builder.EnsureQueue<SampleMessage>();
            builder.AddQueue<SampleMessage>(options => options.Name = "explicit-queue");
        });

        Assert.Equal("explicit-queue", configuration.QueueNamesByMessageType[typeof(SampleMessage)]);
        Assert.Single(configuration.QueueConfigurations);
    }

    [Fact]
    public void EnsureTopic_ShouldYieldToExplicitTopicRegardlessOfOrder()
    {
        var configuration = Build(builder =>
        {
            builder.AddTopic<SampleMessage>(options => options.Name = "explicit-topic");
            builder.EnsureTopic<SampleMessage>();
        });

        Assert.Equal("explicit-topic", configuration.TopicNamesByMessageType[typeof(SampleMessage)]);
        Assert.Empty(configuration.QueueConfigurations);
    }

    [Fact]
    public void EnsureQueue_ShouldRejectMessageAlreadyBoundToTopic()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => Build(builder =>
        {
            builder.AddTopic<SampleMessage>(static _ => { });
            builder.EnsureQueue<SampleMessage>();
        }));

        Assert.Contains("topic is already registered", exception.Message);
    }

    [Fact]
    public void UseSerializerOptions_ShouldFlowIntoConfiguration()
    {
        var options = new System.Text.Json.JsonSerializerOptions();

        var configuration = Build(builder => builder.UseSerializerOptions(options));

        Assert.Same(options, configuration.SerializerOptions);
    }

    private static AzureServiceBusConfiguration Build(Action<AzureServiceBusConfigurationBuilder> configure)
    {
        var services = new ServiceCollection();
        services.AddAzureServiceBus(ConnectionString, configure);

        return services
            .Single(descriptor => descriptor.ServiceType == typeof(AzureServiceBusConfiguration))
            .ImplementationInstance as AzureServiceBusConfiguration
            ?? throw new InvalidOperationException("The Service Bus configuration was not registered.");
    }
}