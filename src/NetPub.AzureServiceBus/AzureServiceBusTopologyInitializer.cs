using Azure.Messaging.ServiceBus;
using Azure.Messaging.ServiceBus.Administration;
using Microsoft.Extensions.Hosting;
using NetPub.AzureServiceBus.Configuration;

namespace NetPub.AzureServiceBus;

/// <summary>
/// Creates the configured queues, topics and subscriptions that do not exist yet.
/// </summary>
public sealed class AzureServiceBusTopologyInitializer(
    ServiceBusAdministrationClient administrationClient,
    AzureServiceBusConfiguration configuration) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        foreach (var queue in configuration.QueueConfigurations)
        {
            await EnsureQueueExistsAsync(queue, cancellationToken).ConfigureAwait(false);
        }

        foreach (var topic in configuration.TopicConfigurations)
        {
            await EnsureTopicExistsAsync(topic, cancellationToken).ConfigureAwait(false);
        }

        foreach (var subscription in configuration.SubscriptionConfigurations)
        {
            await EnsureSubscriptionExistsAsync(subscription, cancellationToken)
                .ConfigureAwait(false);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task EnsureQueueExistsAsync(
        CreateQueueOptions queue,
        CancellationToken cancellationToken)
    {
        if (await administrationClient.QueueExistsAsync(queue.Name, cancellationToken)
                .ConfigureAwait(false))
        {
            return;
        }

        await CreateIgnoringConcurrentCreationAsync(
                () => administrationClient.CreateQueueAsync(queue, cancellationToken))
            .ConfigureAwait(false);
    }

    private async Task EnsureTopicExistsAsync(
        CreateTopicOptions topic,
        CancellationToken cancellationToken)
    {
        if (await administrationClient.TopicExistsAsync(topic.Name, cancellationToken)
                .ConfigureAwait(false))
        {
            return;
        }

        await CreateIgnoringConcurrentCreationAsync(
                () => administrationClient.CreateTopicAsync(topic, cancellationToken))
            .ConfigureAwait(false);
    }

    private async Task EnsureSubscriptionExistsAsync(
        CreateSubscriptionOptions subscription,
        CancellationToken cancellationToken)
    {
        if (await administrationClient.SubscriptionExistsAsync(
                    subscription.TopicName,
                    subscription.SubscriptionName,
                    cancellationToken)
                .ConfigureAwait(false))
        {
            return;
        }

        await CreateIgnoringConcurrentCreationAsync(
                () => administrationClient.CreateSubscriptionAsync(subscription, cancellationToken))
            .ConfigureAwait(false);
    }

    // Several instances of the same service may start at once; losing the race is not an error.
    private static async Task CreateIgnoringConcurrentCreationAsync(Func<Task> create)
    {
        try
        {
            await create().ConfigureAwait(false);
        }
        catch (ServiceBusException exception)
            when (exception.Reason == ServiceBusFailureReason.MessagingEntityAlreadyExists)
        {
        }
    }
}