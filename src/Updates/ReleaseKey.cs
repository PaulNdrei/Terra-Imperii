namespace Terra.Updates;

/// <summary>The public half of the key that signs the releases. `bun run new-release-key` writes it.</summary>
public static class ReleaseKey
{
    /// <summary>Empty until the person makes the key. A new key breaks the updates of installed games.</summary>
    public const string Public = "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEsyL7xmVfU11hM5CwGjrGhYxoEaT7fwMXpT1W1Y+/zNpu+yfmkW+tzHjJ0f8NYRTObkxhu9tRwJVFdpVvzCXhrA==";
}
