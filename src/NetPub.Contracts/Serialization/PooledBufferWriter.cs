using System.Buffers;

namespace NetPub.Contracts.Serialization;

/// <summary>
/// An <see cref="IBufferWriter{T}"/> backed by <see cref="ArrayPool{T}.Shared"/>. The written bytes
/// are handed over through <see cref="Detach"/>, which leaves the writer empty and ready for reuse.
/// </summary>
internal sealed class PooledBufferWriter : IBufferWriter<byte>
{
    private const int MinimumCapacity = 1024;

    private byte[] _buffer = [];
    private int _written;

    public void Advance(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, _buffer.Length - _written);

        _written += count;
    }

    public Memory<byte> GetMemory(int sizeHint = 0)
    {
        EnsureCapacity(sizeHint);

        return _buffer.AsMemory(_written);
    }

    public Span<byte> GetSpan(int sizeHint = 0)
    {
        EnsureCapacity(sizeHint);

        return _buffer.AsSpan(_written);
    }

    /// <summary>
    /// Transfers ownership of the rented array to the returned body and resets the writer.
    /// </summary>
    public PooledMessageBody Detach()
    {
        var body = new PooledMessageBody(_buffer, _written);
        _buffer = [];
        _written = 0;

        return body;
    }

    /// <summary>
    /// Returns the rented array without producing a body; used when serialization fails midway.
    /// </summary>
    public void Discard()
    {
        if (_buffer.Length > 0)
        {
            ArrayPool<byte>.Shared.Return(_buffer);
        }

        _buffer = [];
        _written = 0;
    }

    private void EnsureCapacity(int sizeHint)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(sizeHint);

        if (sizeHint == 0)
        {
            sizeHint = 1;
        }

        var available = _buffer.Length - _written;
        if (available >= sizeHint)
        {
            return;
        }

        var required = checked(_written + sizeHint);
        var newCapacity = Math.Max(Math.Max(required, _buffer.Length * 2), MinimumCapacity);
        var newBuffer = ArrayPool<byte>.Shared.Rent(newCapacity);

        if (_written > 0)
        {
            _buffer.AsSpan(0, _written).CopyTo(newBuffer);
        }

        if (_buffer.Length > 0)
        {
            ArrayPool<byte>.Shared.Return(_buffer);
        }

        _buffer = newBuffer;
    }
}
