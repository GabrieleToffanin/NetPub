using Azure.Messaging.ServiceBus.Administration;
using Microsoft.Extensions.Hosting;
using NetPub.AzureServiceBus.Configuration;

namespace NetPub.AzureServiceBus;

public sealed class AzureServiceBusTopologyInitializer(
    ServiceBusAdministrationClient serviceBusAdministrationClient,
    AzureServiceBusConfiguration configuration) : IHostedService
{
    private bool _isInitialized;

    public Task StartAsync(CancellationToken cancellationToken) =>
        InitializeAsync(cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken) =>
        Task.CompletedTask;

    private async Task InitializeAsync(CancellationToken cancellationToken)
    {
        if (_isInitialized)
        {
            return;
        }

        await EnsureQueuesExistAsync(cancellationToken);
        await EnsureTopicsExistAsync(cancellationToken);
        await EnsureSubscriptionsExistAsync(cancellationToken);

        _isInitialized = true;
    }

    private async Task EnsureQueuesExistAsync(CancellationToken cancellationToken)
    {
        foreach (var queueConfiguration in configuration.QueueConfigurations)
        {
            await EnsureQueueExistsAsync(queueConfiguration, cancellationToken);
        }
    }

    private async Task EnsureTopicsExistAsync(CancellationToken cancellationToken)
    {
        foreach (var topicConfiguration in configuration.TopicConfigurations)
        {
            await EnsureTopicExistsAsync(topicConfiguration, cancellationToken);
        }
    }

    private async Task EnsureSubscriptionsExistAsync(CancellationToken cancellationToken)
    {
        foreach (var subscriptionConfiguration in configuration.SubscriptionConfigurations)
        {
            await EnsureSubscriptionExistsAsync(subscriptionConfiguration, cancellationToken);
        }
    }

    private async Task EnsureQueueExistsAsync(
        CreateQueueOptions queueConfiguration,
        CancellationToken cancellationToken)
    {
        if (await serviceBusAdministrationClient.QueueExistsAsync(
                queueConfiguration.Name,
                cancellationToken))
        {
            return;
        }

        await serviceBusAdministrationClient.CreateQueueAsync(
            queueConfiguration,
            cancellationToken);
    }

    private async Task EnsureTopicExistsAsync(
        CreateTopicOptions topicConfiguration,
        CancellationToken cancellationToken)
    {
        if (await serviceBusAdministrationClient.TopicExistsAsync(
                topicConfiguration.Name,
                cancellationToken))
        {
            return;
        }

        await serviceBusAdministrationClient.CreateTopicAsync(
            topicConfiguration,
            cancellationToken);
    }

    private async Task EnsureSubscriptionExistsAsync(
        CreateSubscriptionOptions subscriptionConfiguration,
        CancellationToken cancellationToken)
    {
        if (await serviceBusAdministrationClient.SubscriptionExistsAsync(
                subscriptionConfiguration.TopicName,
                subscriptionConfiguration.SubscriptionName,
                cancellationToken))
        {
            return;
        }

        await serviceBusAdministrationClient.CreateSubscriptionAsync(
            subscriptionConfiguration,
            cancellationToken);
    }
}