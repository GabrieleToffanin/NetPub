using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace NetPub.Contracts.Diagnostics;

/// <summary>
/// Tracing and metrics emitted by every NetPub provider, following the OpenTelemetry messaging
/// semantic conventions. Subscribe to the <see cref="ActivitySourceName"/> source and the
/// <see cref="MeterName"/> meter to collect them.
/// </summary>
/// <remarks>
/// Every entry point checks for listeners first, so an application that does not collect
/// telemetry pays only for a couple of boolean reads per message.
/// </remarks>
public static class NetPubDiagnostics
{
    public const string ActivitySourceName = "NetPub";

    public const string MeterName = "NetPub";

    public const string AzureServiceBusSystem = "servicebus";

    public const string RabbitMqSystem = "rabbitmq";

    public const string InMemorySystem = "inmemory";

    private const string SystemTag = "messaging.system";
    private const string DestinationTag = "messaging.destination.name";
    private const string OperationTag = "messaging.operation.type";
    private const string MessageTypeTag = "netpub.message.type";
    private const string SubscriberTag = "netpub.subscriber";
    private const string OutcomeTag = "netpub.outcome";

    private static readonly string? Version =
        typeof(NetPubDiagnostics).Assembly.GetName().Version?.ToString();

    private static readonly ActivitySource ActivitySource = new(ActivitySourceName, Version);

    private static readonly Meter Meter = new(MeterName, Version);

    private static readonly Counter<long> PublishedMessages = Meter.CreateCounter<long>(
        "netpub.messages.published",
        "{message}",
        "Messages handed to the broker (or to in-memory subscribers).");

    private static readonly Counter<long> ProcessedMessages = Meter.CreateCounter<long>(
        "netpub.messages.processed",
        "{message}",
        "Messages delivered to subscribers, tagged with the outcome.");

    private static readonly Counter<long> Retries = Meter.CreateCounter<long>(
        "netpub.subscriber.retries",
        "{attempt}",
        "Failed subscriber attempts that were retried in-process.");

    private static readonly Histogram<double> ProcessingDuration = Meter.CreateHistogram<double>(
        "netpub.message.processing.duration",
        "s",
        "Time spent deserializing a message and invoking all of its subscribers.");

    public static Activity? StartPublishActivity(string system, string destination, Type messageType) =>
        StartActivity(system, destination, messageType, "publish", ActivityKind.Producer);

    public static Activity? StartProcessActivity(string system, string destination, Type messageType) =>
        StartActivity(system, destination, messageType, "process", ActivityKind.Consumer);

    public static void RecordPublished(string system, string destination, Type messageType)
    {
        if (!PublishedMessages.Enabled)
        {
            return;
        }

        var tags = new TagList
        {
            { SystemTag, system },
            { DestinationTag, destination },
            { MessageTypeTag, messageType.Name }
        };
        PublishedMessages.Add(1, in tags);
    }

    public static void RecordProcessed(
        string system,
        string destination,
        Type messageType,
        TimeSpan duration,
        bool succeeded)
    {
        if (!ProcessedMessages.Enabled && !ProcessingDuration.Enabled)
        {
            return;
        }

        var tags = new TagList
        {
            { SystemTag, system },
            { DestinationTag, destination },
            { MessageTypeTag, messageType.Name },
            { OutcomeTag, succeeded ? "success" : "failure" }
        };
        ProcessedMessages.Add(1, in tags);
        ProcessingDuration.Record(duration.TotalSeconds, in tags);
    }

    public static void RecordRetry(string system, Type subscriberType)
    {
        if (!Retries.Enabled)
        {
            return;
        }

        var tags = new TagList
        {
            { SystemTag, system },
            { SubscriberTag, subscriberType.Name }
        };
        Retries.Add(1, in tags);
    }

    private static Activity? StartActivity(
        string system,
        string destination,
        Type messageType,
        string operation,
        ActivityKind kind)
    {
        if (!ActivitySource.HasListeners())
        {
            return null;
        }

        var activity = ActivitySource.StartActivity($"{destination} {operation}", kind);
        if (activity is null)
        {
            return null;
        }

        activity.SetTag(SystemTag, system);
        activity.SetTag(DestinationTag, destination);
        activity.SetTag(OperationTag, operation);
        activity.SetTag(MessageTypeTag, messageType.Name);

        return activity;
    }
}
