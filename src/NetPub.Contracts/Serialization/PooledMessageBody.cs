using System.Buffers;

namespace NetPub.Contracts.Serialization;

/// <summary>
/// A serialized message body rented from <see cref="ArrayPool{T}.Shared"/>. Dispose it once the
/// transport no longer references <see cref="Memory"/>.
/// </summary>
public struct PooledMessageBody : IDisposable
{
    private byte[]? _array;

    internal PooledMessageBody(byte[] array, int length)
    {
        _array = array;
        Length = length;
    }

    public int Length { get; }

    public readonly ReadOnlyMemory<byte> Memory =>
        _array is null
            ? throw new ObjectDisposedException(nameof(PooledMessageBody))
            : new ReadOnlyMemory<byte>(_array, 0, Length);

    public void Dispose()
    {
        var array = _array;
        if (array is null)
        {
            return;
        }

        _array = null;
        ArrayPool<byte>.Shared.Return(array);
    }
}
