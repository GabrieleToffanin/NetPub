using Microsoft.CodeAnalysis;
using NetPub.SourceGenerators;
using NetPub.SourceGenerators.Tests.Infrastructure;

namespace NetPub.SourceGenerators.Tests;

public sealed class GeneratorTests
{
    [Fact]
    public void SubscriberGenerator_ShouldEmitAnInMemorySubscriberRegistration()
    {
        var output = RunSubscriberGenerator("""
            public record SamplePayload;
            public record SampleMessage(string Id, string Source, SamplePayload Payload)
                : Message<SamplePayload>(Id, Source, Payload);

            [HandlesMessage<SampleMessage>]
            [Provider(MessagingProvider.InMemory)]
            public sealed partial class SampleSubscriber
            {
                public ValueTask HandleAsync(
                    SampleMessage message,
                    CancellationToken cancellationToken = default) =>
                    ValueTask.CompletedTask;
            }
            """);

        Assert.Empty(output.DiagnosticIds);
        output.AssertCompiles();

        var source = output.GetSource("Subject.SampleSubscriber.g.cs");
        Assert.Contains("IInMemorySubscriber<global::Subject.SampleMessage, global::Subject.SamplePayload>", source);
        Assert.Contains("GetTransport()", source);
        Assert.Contains("SubscriberTransport.Memory", source);
        Assert.Contains("InMemorySubscriberRegistrationFactory.Create<", source);
    }

    [Fact]
    public void SubscriberGenerator_ShouldEmitResultTypeAndRetryPolicy()
    {
        var output = RunSubscriberGenerator("""
            public record RequestPayload;
            public record RequestMessage(string Id, string Source, RequestPayload Payload)
                : Message<RequestPayload, int>(Id, Source, Payload);

            [HandlesMessage<RequestMessage>]
            [Provider(MessagingProvider.InMemory)]
            [Retry(3, InitialDelayMilliseconds = 5, MaxDelayMilliseconds = 20)]
            public sealed partial class RequestSubscriber
            {
                public ValueTask<int> HandleAsync(
                    RequestMessage message,
                    CancellationToken cancellationToken = default) =>
                    ValueTask.FromResult(42);
            }
            """);

        Assert.Empty(output.DiagnosticIds);
        output.AssertCompiles();

        var source = output.GetSource("Subject.RequestSubscriber.g.cs");
        Assert.Contains("IInMemorySubscriber<global::Subject.RequestMessage, global::Subject.RequestPayload, int>", source);
        Assert.Contains("new global::NetPub.Contracts.Resilience.RetryPolicy(3", source);
        Assert.Contains("TimeSpan.FromMilliseconds(5)", source);
        Assert.Contains("InMemorySubscriberRegistrationFactory.Create<", source);
    }

    [Fact]
    public void SubscriberGenerator_ShouldEmitRemoteTransportMetadata()
    {
        var output = RunSubscriberGenerator("""
            public record SamplePayload;
            public record SampleMessage(string Id, string Source, SamplePayload Payload)
                : Message<SamplePayload>(Id, Source, Payload);

            [HandlesMessage<SampleMessage>]
            [Transport(Transport.Topic)]
            [SubscriberCount(2)]
            public sealed partial class SampleSubscriber
            {
                public ValueTask HandleAsync(
                    SampleMessage message,
                    CancellationToken cancellationToken = default) =>
                    ValueTask.CompletedTask;
            }
            """);

        Assert.Empty(output.DiagnosticIds);
        output.AssertCompiles();

        var source = output.GetSource("Subject.SampleSubscriber.g.cs");
        Assert.Contains("ISubscriber<global::Subject.SampleMessage, global::Subject.SamplePayload>", source);
        Assert.Contains("SubscriberTransport.Topic", source);
        Assert.Contains("Create<global::Subject.SampleMessage, global::Subject.SamplePayload>", source);
        Assert.Contains("subscriberCount", source);
    }

    [Theory]
    [InlineData("class SampleSubscriber", "NETPUB001")]
    [InlineData("public partial class SampleSubscriber<T>", "NETPUB002")]
    public void SubscriberGenerator_ShouldReportInvalidSubscriberDeclarations(
        string declaration,
        string diagnosticId)
    {
        var output = RunSubscriberGenerator($$"""
            public record SamplePayload;
            public record SampleMessage(string Id, string Source, SamplePayload Payload)
                : Message<SamplePayload>(Id, Source, Payload);

            [HandlesMessage<SampleMessage>]
            [Provider(MessagingProvider.InMemory)]
            {{declaration}}
            {
                public ValueTask HandleAsync(
                    SampleMessage message,
                    CancellationToken cancellationToken = default) =>
                    ValueTask.CompletedTask;
            }
            """);

        Assert.Contains(diagnosticId, output.DiagnosticIds);
        Assert.Empty(output.HintNames);
    }

    [Fact]
    public void SubscriberGenerator_ShouldReportInvalidMessageAndRetryPolicy()
    {
        var output = RunSubscriberGenerator("""
            public class NotAMessage;

            [HandlesMessage<NotAMessage>]
            [Provider(MessagingProvider.InMemory)]
            [Retry(0, InitialDelayMilliseconds = -1, MaxDelayMilliseconds = 0)]
            public sealed partial class InvalidSubscriber
            {
                public ValueTask HandleAsync(
                    NotAMessage message,
                    CancellationToken cancellationToken = default) =>
                    ValueTask.CompletedTask;
            }
            """);

        Assert.Contains("NETPUB004", output.DiagnosticIds);
    }

    [Fact]
    public void ConfigurationGenerator_ShouldEmitQueueTopicAndSubscriptionImplementations()
    {
        var output = GeneratorHarness.Run(
            SubjectSource("""
                public record SamplePayload;
                public record SampleMessage(string Id, string Source, SamplePayload Payload)
                    : Message<SamplePayload>(Id, Source, Payload);

                [QueueConfiguration<SampleMessage>]
                public sealed partial class QueueConfiguration
                {
                    public Azure.Messaging.ServiceBus.Administration.CreateQueueOptions Configure(
                        Azure.Messaging.ServiceBus.Administration.CreateQueueOptions options) => options;
                }

                [TopicConfiguration<SampleMessage>]
                public sealed partial class TopicConfiguration
                {
                    public Azure.Messaging.ServiceBus.Administration.CreateTopicOptions Configure(
                        Azure.Messaging.ServiceBus.Administration.CreateTopicOptions options) => options;
                }

                [HandlesMessage<SampleMessage>]
                public sealed partial class SampleSubscriber
                {
                    public ValueTask HandleAsync(
                        SampleMessage message,
                        CancellationToken cancellationToken = default) =>
                        ValueTask.CompletedTask;
                }

                [SubscriberConfiguration<SampleSubscriber>]
                public sealed partial class SubscriptionConfiguration
                {
                    public Azure.Messaging.ServiceBus.Administration.CreateSubscriptionOptions Configure(
                        Azure.Messaging.ServiceBus.Administration.CreateSubscriptionOptions options) => options;
                }
                """),
            new ConfigurationGenerator());

        Assert.Empty(output.DiagnosticIds);
        output.AssertCompiles();
        Assert.Contains("IQueueConfiguration", output.GetSource("Subject.QueueConfiguration.g.cs"));
        Assert.Contains("ITopicConfiguration", output.GetSource("Subject.TopicConfiguration.g.cs"));
        Assert.Contains("ISubscriptionConfiguration", output.GetSource("Subject.SubscriptionConfiguration.g.cs"));
        Assert.Contains("GetSubscriberType", output.GetSource("Subject.SubscriptionConfiguration.g.cs"));
    }

    [Fact]
    public void ConfigurationGenerator_ShouldRejectInMemoryEntityConfiguration()
    {
        var output = GeneratorHarness.Run(
            SubjectSource("""
                public record SamplePayload;
                public record SampleMessage(string Id, string Source, SamplePayload Payload)
                    : Message<SamplePayload>(Id, Source, Payload);

                [Provider(MessagingProvider.InMemory)]
                [QueueConfiguration<SampleMessage>]
                public sealed partial class QueueConfiguration
                {
                    public Azure.Messaging.ServiceBus.Administration.CreateQueueOptions Configure(
                        Azure.Messaging.ServiceBus.Administration.CreateQueueOptions options) => options;
                }
                """),
            new ConfigurationGenerator());

        Assert.Contains("NETPUB009", output.DiagnosticIds);
        Assert.Empty(output.HintNames);
    }

    [Fact]
    public void RegistrationGenerator_ShouldEmitModuleAndAggregatedAddNetPub()
    {
        var output = GeneratorHarness.Run(
            SubjectSource("""
                public record SamplePayload;
                public record SampleMessage(string Id, string Source, SamplePayload Payload)
                    : Message<SamplePayload>(Id, Source, Payload);

                [HandlesMessage<SampleMessage>]
                [Provider(MessagingProvider.InMemory)]
                public sealed partial class SampleSubscriber
                {
                    public ValueTask HandleAsync(
                        SampleMessage message,
                        CancellationToken cancellationToken = default) =>
                        ValueTask.CompletedTask;
                }
                """),
            new SubscriberGenerator(),
            new RegistrationGenerator());

        Assert.Empty(output.DiagnosticIds);
        output.AssertCompiles();

        var module = output.GetSource("NetPubModule.g.cs");
        var registration = output.GetSource("NetPubServiceCollectionExtensions.g.cs");
        Assert.Contains("ConfigureInMemory", module);
        Assert.Contains("AddSubscriber<global::Subject.SampleSubscriber>", module);
        Assert.Contains("AddNetPub", registration);
        Assert.Contains("AddInMemory", registration);
    }

    [Fact]
    public void RegistrationGenerator_ShouldReportConflictingEntityConfigurations()
    {
        var output = GeneratorHarness.Run(
            SubjectSource("""
                public record SamplePayload;
                public record SampleMessage(string Id, string Source, SamplePayload Payload)
                    : Message<SamplePayload>(Id, Source, Payload);

                [QueueConfiguration<SampleMessage>]
                public sealed partial class QueueConfiguration
                {
                    public Azure.Messaging.ServiceBus.Administration.CreateQueueOptions Configure(
                        Azure.Messaging.ServiceBus.Administration.CreateQueueOptions options) => options;
                }

                [TopicConfiguration<SampleMessage>]
                public sealed partial class TopicConfiguration
                {
                    public Azure.Messaging.ServiceBus.Administration.CreateTopicOptions Configure(
                        Azure.Messaging.ServiceBus.Administration.CreateTopicOptions options) => options;
                }
                """),
            new RegistrationGenerator());

        Assert.Contains("NETPUB007", output.DiagnosticIds);
        Assert.DoesNotContain("NetPubModule.g.cs", output.HintNames);
    }

    [Fact]
    public void RegistrationGenerator_ShouldReportMultipleResultSubscribers()
    {
        var output = GeneratorHarness.Run(
            SubjectSource("""
                public record RequestPayload;
                public record RequestMessage(string Id, string Source, RequestPayload Payload)
                    : Message<RequestPayload, int>(Id, Source, Payload);

                [HandlesMessage<RequestMessage>]
                [Provider(MessagingProvider.InMemory)]
                public sealed partial class FirstSubscriber
                {
                    public ValueTask<int> HandleAsync(
                        RequestMessage message,
                        CancellationToken cancellationToken = default) =>
                        ValueTask.FromResult(1);
                }

                [HandlesMessage<RequestMessage>]
                [Provider(MessagingProvider.InMemory)]
                public sealed partial class SecondSubscriber
                {
                    public ValueTask<int> HandleAsync(
                        RequestMessage message,
                        CancellationToken cancellationToken = default) =>
                        ValueTask.FromResult(2);
                }
                """),
            new SubscriberGenerator(),
            new RegistrationGenerator());

        Assert.Contains("NETPUB012", output.DiagnosticIds);
        Assert.Equal(2, output.DiagnosticIds.Count(id => id == "NETPUB012"));
    }

    [Fact]
    public void IncrementalGenerators_ShouldReuseResultsForAnEquivalentCompilation()
    {
        var reasons = GeneratorHarness.RunTwiceAndCollectStepReasons(
            SubjectSource("""
                public record SamplePayload;
                public record SampleMessage(string Id, string Source, SamplePayload Payload)
                    : Message<SamplePayload>(Id, Source, Payload);

                [HandlesMessage<SampleMessage>]
                [Provider(MessagingProvider.InMemory)]
                public sealed partial class SampleSubscriber
                {
                    public ValueTask HandleAsync(
                        SampleMessage message,
                        CancellationToken cancellationToken = default) =>
                        ValueTask.CompletedTask;
                }
                """),
            new SubscriberGenerator(),
            new RegistrationGenerator());

        Assert.NotEmpty(reasons);
        Assert.All(reasons, reason => Assert.Equal(IncrementalStepRunReason.Cached, reason));
    }

    private static GeneratorOutput RunSubscriberGenerator(string declarations) =>
        GeneratorHarness.Run(
            SubjectSource(declarations),
            new SubscriberGenerator());

    private static string SubjectSource(string declarations) => """
        using System;
        using System.Threading;
        using System.Threading.Tasks;
        using NetPub.Contracts.Messaging;
        using NetPub.InMemory.Subscribing;

        namespace Subject;

        """ + declarations;
}
