using System.Buffers.Binary;
using Terra.Net.Wire;

namespace Terra.Net.Messages;

/// <summary>Whole messages over a wire. Each one has its length before it.</summary>
internal sealed class Line(IWire wire, TimeProvider time) : IDisposable
{
    private const double SecondsBetweenPings = 1;

    private readonly byte[] _in = new byte[MessageFormat.MostBytes + 4];
    private int _count;
    private long _heard = time.GetTimestamp();
    private long _spoke = time.GetTimestamp();

    public bool IsOpen => wire.IsOpen;

    public int Waiting => wire.Waiting;

    /// <summary>The seconds since the last byte of the other side.</summary>
    public double Silence => time.GetElapsedTime(_heard).TotalSeconds;

    public void Send(Message message) => SendWritten(MessageFormat.Write(message));

    public void SendWritten(byte[] message)
    {
        if (message.Length > MessageFormat.MostBytes)
        {
            throw new InvalidOperationException($"A message has {message.Length} bytes.");
        }
        var bytes = new byte[message.Length + 4];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, message.Length);
        message.CopyTo(bytes, 4);
        wire.Send(bytes);
        _spoke = time.GetTimestamp();
    }

    /// <summary>The next whole message, or null.</summary>
    public Message? Next()
    {
        while (true)
        {
            var length = _count < 4 ? 0 : BinaryPrimitives.ReadInt32LittleEndian(_in);
            if (_count >= 4 && length is <= 0 or > MessageFormat.MostBytes)
            {
                throw new DamagedException($"A message cannot have {length} bytes.");
            }
            if (_count >= 4 && _count >= length + 4)
            {
                var message = _in.AsSpan(4, length).ToArray();
                _count -= length + 4;
                _in.AsSpan(length + 4, _count).CopyTo(_in);
                return MessageFormat.Read(message);
            }
            var read = wire.Read(_in.AsSpan(_count));
            if (read == 0)
            {
                return null;
            }
            _count += read;
            _heard = time.GetTimestamp();
        }
    }

    /// <summary>A silent computer still says that it is here.</summary>
    public void KeepAlive()
    {
        if (time.GetElapsedTime(_spoke).TotalSeconds >= SecondsBetweenPings)
        {
            Send(new Ping());
        }
    }

    /// <summary>Says why, and closes.</summary>
    public void Close(Reason reason, string version)
    {
        Send(new Closed(reason, version));
        wire.Finish();
    }

    public void Dispose() => wire.Dispose();
}
