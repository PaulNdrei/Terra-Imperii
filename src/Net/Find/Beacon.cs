using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Terra.Net.Messages;
using Terra.Net.Sharing;
using Terra.Net.Wire;

namespace Terra.Net.Find;

/// <summary>A game on the local network.</summary>
/// <param name="Id">The number of this game. A computer with two networks answers two times.</param>
/// <param name="Name">The name of the host.</param>
/// <param name="Version">The version of its game.</param>
/// <param name="Players">The players now.</param>
/// <param name="Address">Where to go in.</param>
public sealed record FoundGame(long Id, string Name, string Version, int Players, string Address)
{
    public bool IsFull => Players >= MessageFormat.MostPlayers;
}

/// <summary>The words of the search. Its format never changes, so a game finds other versions and can say so.</summary>
internal static class FindFormat
{
    public static readonly byte[] Question = "TERRA IMPERII?"u8.ToArray();
    private static readonly byte[] Mark = "TERRA IMPERII!"u8.ToArray();

    public static byte[] Answer(long id, string name, string version, int players, int port)
    {
        var to = new ByteWriter();
        to.Raw(Mark);
        to.Number(id);
        to.Text(name);
        to.Text(version);
        to.Number(players);
        to.Number(port);
        return to.ToArray();
    }

    /// <summary>The answer of a host, or null for anything else.</summary>
    public static FoundGame? Read(byte[] bytes, IPAddress from)
    {
        if (!bytes.AsSpan().StartsWith(Mark))
        {
            return null;
        }
        try
        {
            var reader = new ByteReader(bytes.AsMemory(Mark.Length));
            var (id, name, version, players, port) = (reader.Number(), PlayerNames.Clean(reader.Text(MessageFormat.MostNameBytes)), PlayerNames.Clean(reader.Text(60)), reader.Count(100), reader.Count(ushort.MaxValue));
            return new(id, name, version, players, $"{from}:{port}");
        }
        catch (DamagedException)
        {
            return null;
        }
    }
}

/// <summary>Tells a computer that asks that a game is here.</summary>
public sealed class Beacon : IDisposable
{
    private const int MostAnswersAtOnce = 20;
    private const int MillisecondsBetweenLooks = 50;

    private readonly long _id = Random.Shared.NextInt64();
    private readonly Host _host;
    private readonly string _version;
    private readonly int _port;
    private readonly Socket _socket = Udp();
    private readonly Timer _timer;

    /// <param name="host">The game.</param>
    /// <param name="version">The version of the game.</param>
    /// <param name="port">The port of its door.</param>
    /// <param name="listens">The port for the questions.</param>
    /// <param name="only">Hears only this address of the computer, or all of them without it.</param>
    public Beacon(Host host, string version, int port, int listens = TcpWire.Port, IPAddress? only = null)
    {
        (_host, _version, _port) = (host, version, port);

        // Two hosts on one computer share the port.
        _socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
        try
        {
            _socket.Bind(new IPEndPoint(only ?? IPAddress.Any, listens));
        }
        catch (SocketException)
        {
            // Nobody finds this game, but a typed address still works.
            _socket.Dispose();
        }
        _timer = new(_ => Answer(), null, 0, MillisecondsBetweenLooks);
    }

    public void Dispose()
    {
        _timer.Dispose();
        _socket.Dispose();
    }

    internal static Socket Udp() => new(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { Blocking = false, EnableBroadcast = true };

    /// <summary>The next packet, or null.</summary>
    internal static (byte[] Bytes, IPEndPoint From)? Next(Socket socket)
    {
        var bytes = new byte[512];
        EndPoint from = new IPEndPoint(IPAddress.Any, 0);
        try
        {
            return (bytes[..socket.ReceiveFrom(bytes, ref from)], (IPEndPoint)from);
        }
        catch (Exception error) when (error is SocketException or ObjectDisposedException)
        {
            // Nothing is here, or the packet was too large to be ours.
            return null;
        }
    }

    private void Answer()
    {
        for (var i = 0; i < MostAnswersAtOnce && Next(_socket) is { } question; i++)
        {
            if (!question.Bytes.AsSpan().SequenceEqual(FindFormat.Question))
            {
                continue;
            }
            var players = _host.Players;
            try
            {
                _socket.SendTo(FindFormat.Answer(_id, players[0].Name, _version, players.Count, _port), question.From);
            }
            catch (Exception error) when (error is SocketException or ObjectDisposedException)
            {
                // The one who asked went away.
            }
        }
    }
}

/// <summary>Asks all computers of the local network for games.</summary>
/// <param name="port">The port for the questions.</param>
/// <param name="time">The clock.</param>
/// <param name="only">Asks only this address, or all networks without it.</param>
public sealed class Finder(int port = TcpWire.Port, TimeProvider? time = null, IPAddress? only = null) : IDisposable
{
    private const double SecondsBetweenQuestions = 1;
    private const double SecondsToForget = 4;
    private const int MostGames = 30;

    private readonly TimeProvider _time = time ?? TimeProvider.System;
    private readonly Socket _socket = Bound(only);
    private readonly Dictionary<long, (FoundGame Game, long Seen)> _games = [];
    private long? _asked;

    /// <summary>The games of this moment. Call it again and again: it also asks.</summary>
    public IReadOnlyList<FoundGame> Look()
    {
        if (_asked is not { } last || _time.GetElapsedTime(last).TotalSeconds >= SecondsBetweenQuestions)
        {
            _asked = _time.GetTimestamp();
            foreach (var place in only is null ? Places() : [only])
            {
                Ask(place);
            }
        }
        for (var i = 0; i < MostGames && Beacon.Next(_socket) is { } answer; i++)
        {
            if (FindFormat.Read(answer.Bytes, answer.From.Address) is { } game && (_games.ContainsKey(game.Id) || _games.Count < MostGames))
            {
                // The address of the first answer stays, so the list does not change all the time.
                var address = _games.TryGetValue(game.Id, out var known) ? known.Game.Address : game.Address;
                _games[game.Id] = (game with { Address = address }, _time.GetTimestamp());
            }
        }
        foreach (var old in _games.Where(item => _time.GetElapsedTime(item.Value.Seen).TotalSeconds > SecondsToForget).Select(item => item.Key).ToArray())
        {
            _games.Remove(old);
        }
        return [.. _games.Values.Select(item => item.Game).OrderBy(game => game.Name, StringComparer.Ordinal).ThenBy(game => game.Id)];
    }

    public void Dispose() => _socket.Dispose();

    /// <summary>The addresses of this computer in its local networks. A player can read one to a friend.</summary>
    public static IReadOnlyList<string> OwnAddresses() => [.. Networks().Select(item => $"{item.Address}")];

    private static Socket Bound(IPAddress? only)
    {
        var socket = Beacon.Udp();
        if (only is not null)
        {
            socket.Bind(new IPEndPoint(only, 0));
        }
        return socket;
    }

    private void Ask(IPAddress place)
    {
        try
        {
            _socket.SendTo(FindFormat.Question, new IPEndPoint(place, port));
        }
        catch (SocketException)
        {
            // This network is off. The others can still answer.
        }
    }

    // The general broadcast goes only to one network of a computer with several, so each one gets its own question.
    private static IEnumerable<IPAddress> Places()
    {
        yield return IPAddress.Loopback;
        yield return IPAddress.Broadcast;
        foreach (var item in Networks())
        {
            var (address, mask) = (item.Address.GetAddressBytes(), item.IPv4Mask.GetAddressBytes());
            yield return new([.. address.Zip(mask, (one, other) => (byte)(one | ~other))]);
        }
    }

    private static UnicastIPAddressInformation[] Networks()
    {
        try
        {
            return [.. NetworkInterface.GetAllNetworkInterfaces()
                .Where(network => network.OperationalStatus == OperationalStatus.Up && network.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                .OrderByDescending(network => network.GetIPProperties().GatewayAddresses.Count)
                .SelectMany(network => network.GetIPProperties().UnicastAddresses)
                .Where(item => item.Address.AddressFamily == AddressFamily.InterNetwork)];
        }
        catch (NetworkInformationException)
        {
            return [];
        }
    }
}
