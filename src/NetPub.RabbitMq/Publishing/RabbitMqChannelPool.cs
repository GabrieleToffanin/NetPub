using System.Collections.Concurrent;
using RabbitMQ.Client;

namespace NetPub.RabbitMq.Publishing;

/// <summary>
/// A bounded pool of publishing channels on the shared connection. Channels are not thread safe,
/// so each publication rents one for its duration; the bound caps broker resources while letting
/// publications proceed in parallel.
/// </summary>
internal sealed class RabbitMqChannelPool(
    RabbitMqConnectionAccessor connectionAccessor,
    int capacity,
    CreateChannelOptions channelOptions) : IAsyncDisposable
{
    private readonly ConcurrentQueue<IChannel> _idle = new();
    private readonly SemaphoreSlim _capacity = new(capacity, capacity);
    private volatile bool _disposed;

    public async ValueTask<IChannel> RentAsync(CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        await _capacity.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            while (_idle.TryDequeue(out var channel))
            {
                if (channel.IsOpen)
                {
                    return channel;
                }

                await channel.DisposeAsync().ConfigureAwait(false);
            }

            var connection = await connectionAccessor.GetConnectionAsync(cancellationToken)
                .ConfigureAwait(false);

            return await connection.CreateChannelAsync(channelOptions, cancellationToken)
                .ConfigureAwait(false);
        }
        catch
        {
            _capacity.Release();
            throw;
        }
    }

    public ValueTask ReturnAsync(IChannel channel)
    {
        if (channel.IsOpen && !_disposed)
        {
            _idle.Enqueue(channel);
            _capacity.Release();

            return ValueTask.CompletedTask;
        }

        return DisposeAndReleaseAsync(channel);
    }

    public async ValueTask DisposeAsync()
    {
        _disposed = true;

        while (_idle.TryDequeue(out var channel))
        {
            await channel.DisposeAsync().ConfigureAwait(false);
        }

        _capacity.Dispose();
    }

    private async ValueTask DisposeAndReleaseAsync(IChannel channel)
    {
        try
        {
            await channel.DisposeAsync().ConfigureAwait(false);
        }
        finally
        {
            if (!_disposed)
            {
                _capacity.Release();
            }
        }
    }
}