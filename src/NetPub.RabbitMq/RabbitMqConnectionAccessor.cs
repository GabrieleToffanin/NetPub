using RabbitMQ.Client;

namespace NetPub.RabbitMq;

/// <summary>
/// Opens a single shared <see cref="IConnection"/> on first use and hands it out to publishers
/// and consumers. RabbitMQ connections are expensive; channels are the cheap per-consumer unit.
/// </summary>
public sealed class RabbitMqConnectionAccessor(IConnectionFactory connectionFactory) : IAsyncDisposable
{
    private readonly SemaphoreSlim _connectionLock = new(1, 1);
    private IConnection? _connection;

    public async ValueTask<IConnection> GetConnectionAsync(CancellationToken cancellationToken = default)
    {
        if (_connection is { IsOpen: true })
        {
            return _connection;
        }

        await _connectionLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_connection is { IsOpen: true })
            {
                return _connection;
            }

            await DisposeConnectionAsync().ConfigureAwait(false);
            _connection = await connectionFactory.CreateConnectionAsync(cancellationToken)
                .ConfigureAwait(false);

            return _connection;
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _connectionLock.WaitAsync().ConfigureAwait(false);
        try
        {
            await DisposeConnectionAsync().ConfigureAwait(false);
        }
        finally
        {
            _connectionLock.Release();
            _connectionLock.Dispose();
        }
    }

    private async ValueTask DisposeConnectionAsync()
    {
        if (_connection is null)
        {
            return;
        }

        await _connection.DisposeAsync().ConfigureAwait(false);
        _connection = null;
    }
}
