using System.Net;
using System.Net.Sockets;

namespace Terra.Net.Wire;

/// <summary>Bytes over TCP, for the local network.</summary>
public sealed class TcpWire : IWire
{
    /// <summary>The first port that a host tries, for TCP and for the search with UDP.</summary>
    public const int Port = 47610;

    private const int MostWaiting = 4 << 20;
    private static readonly TimeSpan TimeToConnect = TimeSpan.FromSeconds(6);
    private static readonly TimeSpan TimeToRead = TimeSpan.FromSeconds(2);

    // Very many visitors must not take all sockets of this computer.
    private const int MostGoodbyes = 64;
    private static int _goodbyes;

    private readonly Socket _socket;
    private byte[] _out = [];
    private int _sent;
    private bool _isFinishing;

    internal TcpWire(Socket socket)
    {
        _socket = socket;
        (_socket.Blocking, _socket.NoDelay) = (false, true);
    }

    public bool IsOpen { get; private set; } = true;

    public int Waiting => _out.Length - _sent;

    /// <summary>Goes to a host. The text is a name or a number, with a port if it is not the usual one.</summary>
    public static async Task<IWire> Connect(string address, CancellationToken stop = default)
    {
        var (name, port) = Split(address);
        using var late = CancellationTokenSource.CreateLinkedTokenSource(stop);
        late.CancelAfter(TimeToConnect);
        var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        try
        {
            var places = await Dns.GetHostAddressesAsync(name, AddressFamily.InterNetwork, late.Token).ConfigureAwait(false);
            await socket.ConnectAsync(places, port, late.Token).ConfigureAwait(false);
            return new TcpWire(socket);
        }
        catch (Exception error)
        {
            socket.Dispose();
            throw error is SocketException or OperationCanceledException or ArgumentException ? new IOException($"Nobody answers at {address}.", error) : error;
        }
    }

    internal static (string Name, int Port) Split(string address)
    {
        var parts = address.Trim().Split(':');
        return parts.Length == 2 && ushort.TryParse(parts[1], out var port) && port > 0 ? (parts[0], port)
            : parts is [{ Length: > 0 } name] ? (name, Port)
            : throw new IOException($"\"{address}\" is not an address.");
    }

    public void Send(ReadOnlySpan<byte> bytes)
    {
        if (!IsOpen || _isFinishing)
        {
            return;
        }
        if (Waiting + bytes.Length > MostWaiting)
        {
            // The other side does not read. It must not fill the memory of this computer.
            Dispose();
            return;
        }
        _out = [.. _out.AsSpan(_sent), .. bytes];
        _sent = 0;
        Flush();
    }

    public int Read(Span<byte> into)
    {
        if (IsOpen)
        {
            Flush();
        }
        if (!IsOpen)
        {
            return 0;
        }
        try
        {
            var count = _socket.Receive(into, SocketFlags.None, out var error);
            if (error == SocketError.WouldBlock)
            {
                return 0;
            }
            if (count == 0 || error != SocketError.Success)
            {
                Dispose();
                return 0;
            }
            return count;
        }
        catch (Exception error) when (error is SocketException or ObjectDisposedException)
        {
            Dispose();
            return 0;
        }
    }

    public void Finish()
    {
        if (!IsOpen || _isFinishing)
        {
            return;
        }
        Flush();
        if (!IsOpen)
        {
            return;
        }
        (_isFinishing, IsOpen) = (true, false);
        if (Interlocked.Increment(ref _goodbyes) > MostGoodbyes)
        {
            Interlocked.Decrement(ref _goodbyes);
            _socket.Dispose();
            return;
        }
        _ = SayGoodbye();
    }

    public void Dispose()
    {
        if (!_isFinishing)
        {
            _socket.Dispose();
        }
        IsOpen = false;
    }

    // The last bytes can wait behind a city on its way. And unread bytes make the system throw away our last words, so the
    // socket stays for a moment after them.
    private async Task SayGoodbye()
    {
        try
        {
            for (var end = Environment.TickCount64 + (long)TimeToRead.TotalMilliseconds; Waiting > 0 && Environment.TickCount64 < end;)
            {
                await Task.Delay(5).ConfigureAwait(false);
                Flush();
            }
            _socket.Shutdown(SocketShutdown.Send);
            await Task.Delay(TimeToRead).ConfigureAwait(false);
        }
        catch (Exception error) when (error is SocketException or ObjectDisposedException)
        {
            // The other side is gone already.
        }
        _socket.Dispose();
        Interlocked.Decrement(ref _goodbyes);
    }

    private void Flush()
    {
        try
        {
            while ((IsOpen || _isFinishing) && Waiting > 0)
            {
                var count = _socket.Send(_out.AsSpan(_sent), SocketFlags.None, out var error);
                if (error == SocketError.WouldBlock)
                {
                    return;
                }
                if (error != SocketError.Success)
                {
                    // Nobody reads the rest.
                    _sent = _out.Length;
                    Dispose();
                    return;
                }
                _sent += count;
            }
        }
        catch (Exception error) when (error is SocketException or ObjectDisposedException)
        {
            _sent = _out.Length;
            Dispose();
        }
    }
}

/// <summary>Listens for computers of the local network. The next ports are for a second host on one computer.</summary>
public sealed class TcpDoor : IDoor
{
    private const int MostPorts = 10;
    private readonly Socket _socket;

    /// <param name="first">The first port to try, or 0 for any free one.</param>
    /// <param name="only">Hears only this address of the computer, or all of them without it.</param>
    public TcpDoor(int first = TcpWire.Port, IPAddress? only = null)
    {
        for (var i = 0; ; i++)
        {
            _socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp) { Blocking = false, ExclusiveAddressUse = true };
            try
            {
                _socket.Bind(new IPEndPoint(only ?? IPAddress.Any, first == 0 ? 0 : first + i));
                _socket.Listen(8);
                Port = ((IPEndPoint)_socket.LocalEndPoint!).Port;
                return;
            }
            catch (SocketException error)
            {
                _socket.Dispose();
                if (first == 0 || i + 1 == MostPorts)
                {
                    throw new IOException("No port is free for the other players.", error);
                }
            }
        }
    }

    public int Port { get; }

    public IWire? Accept()
    {
        try
        {
            return new TcpWire(_socket.Accept());
        }
        catch (Exception error) when (error is SocketException or ObjectDisposedException)
        {
            // Nobody is here, or somebody already went away.
            return null;
        }
    }

    public void Dispose() => _socket.Dispose();
}
