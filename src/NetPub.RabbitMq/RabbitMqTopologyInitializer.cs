using Microsoft.Extensions.Hosting;
using NetPub.RabbitMq.Configuration;
using RabbitMQ.Client;

namespace NetPub.RabbitMq;

/// <summary>
/// Declares the configured queues, exchanges and bindings. Declarations are idempotent on the
/// broker, so running this on every start is safe.
/// </summary>
public sealed class RabbitMqTopologyInitializer(
    RabbitMqConnectionAccessor connectionAccessor,
    RabbitMqConfiguration configuration) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var connection = await connectionAccessor.GetConnectionAsync(cancellationToken)
            .ConfigureAwait(false);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        foreach (var queue in configuration.QueueConfigurations)
        {
            await DeclareQueueAsync(channel, queue, cancellationToken).ConfigureAwait(false);
        }

        foreach (var topic in configuration.TopicConfigurations)
        {
            await DeclareExchangeAsync(channel, topic, cancellationToken).ConfigureAwait(false);
        }

        foreach (var subscription in configuration.SubscriptionConfigurations)
        {
            await DeclareSubscriptionAsync(channel, subscription, cancellationToken)
                .ConfigureAwait(false);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private static Task DeclareQueueAsync(
        IChannel channel,
        RabbitMqQueueOptions queue,
        CancellationToken cancellationToken) =>
        channel.QueueDeclareAsync(
            queue.Name,
            queue.Durable,
            queue.Exclusive,
            queue.AutoDelete,
            queue.Arguments,
            cancellationToken: cancellationToken);

    private static Task DeclareExchangeAsync(
        IChannel channel,
        RabbitMqTopicOptions topic,
        CancellationToken cancellationToken) =>
        channel.ExchangeDeclareAsync(
            topic.Name,
            topic.ExchangeType,
            topic.Durable,
            topic.AutoDelete,
            topic.Arguments,
            cancellationToken: cancellationToken);

    private static async Task DeclareSubscriptionAsync(
        IChannel channel,
        RabbitMqSubscriptionOptions subscription,
        CancellationToken cancellationToken)
    {
        await channel.QueueDeclareAsync(
                subscription.Name,
                subscription.Durable,
                subscription.Exclusive,
                subscription.AutoDelete,
                subscription.Arguments,
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        await channel.QueueBindAsync(
                subscription.Name,
                subscription.TopicName,
                subscription.RoutingKey,
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);
    }
}
