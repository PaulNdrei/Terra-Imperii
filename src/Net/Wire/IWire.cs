namespace Terra.Net.Wire;

/// <summary>The way of the bytes between two computers. No method ever waits.</summary>
public interface IWire : IDisposable
{
    /// <summary>False after the other side closed and all its bytes are read, or after an error.</summary>
    bool IsOpen { get; }

    /// <summary>The bytes that still wait on this computer.</summary>
    int Waiting { get; }

    void Send(ReadOnlySpan<byte> bytes);

    /// <summary>Reads what is here now, and also sends what waits. 0 means nothing new.</summary>
    int Read(Span<byte> into);

    /// <summary>Closes after the last bytes are gone. The other side can still read them.</summary>
    void Finish();
}

/// <summary>Where other computers come in.</summary>
public interface IDoor : IDisposable
{
    /// <summary>The next computer that wants to come in, or null.</summary>
    IWire? Accept();
}
