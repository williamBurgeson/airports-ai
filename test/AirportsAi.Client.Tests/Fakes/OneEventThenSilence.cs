using System.Text;

namespace AirportsAi.Client.Tests.Fakes;

/// <summary>
/// A response stream that sends one event, then waits for more that never come, as a stream does
/// while the model is thinking. Reading it can only end by cancelling.
/// </summary>
public sealed class OneEventThenSilence(string eventText) : Stream
{
    private readonly byte[] _first = Encoding.UTF8.GetBytes(eventText);
    private bool _sent;

    public override bool CanRead => true;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        if (!_sent)
        {
            _sent = true;
            _first.CopyTo(buffer);
            return _first.Length;
        }

        await Task.Delay(Timeout.Infinite, cancellationToken);
        return 0;
    }

    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}
