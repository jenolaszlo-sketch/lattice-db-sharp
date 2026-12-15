namespace LatticeDbSharp;

/// <summary>Stable classifications independent of transport error numbers.</summary>
public enum LatticeChangeError
{
    Disabled,
    Unenrolled,
    Gap,
    Position,
    Size,
    MissingAnchor,
    Mismatch,
    History,
    Corrupt,
    Busy,
    ReadOnly,
    Io,
    Memory,
    Protocol,
    CheckpointConflict
}

/// <summary>CDC operation failed. Preserve the underlying exception if one exists.</summary>
public class LatticeChangeFeedException : Exception
{
    /// <summary>Classification for recovery policy.</summary>
    public LatticeChangeError Error { get; }

    /// <summary>Operation name without path, payload or token.</summary>
    public string Operation { get; }

    /// <summary>Raw bridge return code, absent for managed errors.</summary>
    public int? NativeCode { get; }

    internal LatticeChangeFeedException(LatticeChangeError error, string operation, int? nativeCode, string? message = null, Exception? inner = null)
        : base(message ?? $"{operation}: {error}", inner)
    {
        Error = error;
        Operation = operation;
        NativeCode = nativeCode;
    }
}

/// <summary>Required coverage expired. Never automatically advance.</summary>
public sealed class LatticeChangeFeedGapException : LatticeChangeFeedException
{
    /// <summary>Requested boundary when available.</summary>
    public LatticeChangePosition? Requested { get; }

    /// <summary>Best-effort observed floor, absent if diagnostic status unavailable.</summary>
    public ulong? Floor { get; }

    internal LatticeChangeFeedGapException(LatticeChangePosition? requested, ulong? floor)
        : base(LatticeChangeError.Gap, "cdc/read", -5, "Required history has been trimmed (GAP).")
    {
        Requested = requested;
        Floor = floor;
    }
}

/// <summary>Maps native CDC return codes to managed LatticeChangeError.</summary>
internal static class NativeCdcErrorMap
{
    internal static LatticeChangeError Map(int code)
    {
        return code switch
        {
            0 => throw new ArgumentException("OK should not map to error"),
            1 => throw new ArgumentException("EMPTY handled separately"),
            2 => throw new ArgumentException("NONE handled separately"),
            -1 => LatticeChangeError.Protocol,
            -2 => LatticeChangeError.Protocol,
            -3 => LatticeChangeError.Disabled,
            -4 => LatticeChangeError.Unenrolled,
            -5 => LatticeChangeError.Gap,
            -6 => LatticeChangeError.Position,
            -7 => LatticeChangeError.Size,
            -8 => LatticeChangeError.MissingAnchor,
            -9 => LatticeChangeError.Mismatch,
            -10 => LatticeChangeError.History,
            -11 => LatticeChangeError.Corrupt,
            -12 => LatticeChangeError.Busy,
            -13 => LatticeChangeError.ReadOnly,
            -14 => LatticeChangeError.Io,
            -15 => LatticeChangeError.Memory,
            -16 => LatticeChangeError.Protocol,
            _ => LatticeChangeError.Protocol,
        };
    }

    internal static void ThrowIfFailed(int code, string operation)
    {
        if (code == 0) return; // OK
        if (code == 1) throw new LatticeChangeFeedException(LatticeChangeError.Gap, operation, code, "Read reached validated tail (EMPTY).");
        if (code == 2) throw new LatticeChangeFeedException(LatticeChangeError.Gap, operation, code, "Anchor not found (NONE).");
        throw new LatticeChangeFeedException(Map(code), operation, code);
    }
}

/// <summary>CDC token layout (106 bytes) matching native token format.</summary>
internal readonly record struct NativeCdcToken
{
    private readonly byte[] _bytes;

    internal NativeCdcToken(byte[] bytes)
    {
        if (bytes.Length != 106) throw new ArgumentException("CDC token must be 106 bytes");
        _bytes = bytes;
    }

    internal static NativeCdcToken Origin(Guid history)
    {
        var bytes = new byte[106];
        var historyBytes = history.ToByteArray();
        if (historyBytes.Length != 16) throw new ArgumentException("History must be 16 bytes");
        Array.Copy(historyBytes, 0, bytes, 0, 16);
        bytes[16] = 0; // TOKEN_ORIGIN
        return new NativeCdcToken(bytes);
    }

    internal static NativeCdcToken Anchor(Guid history, byte[] anchorBytes)
    {
        if (anchorBytes.Length != 89) throw new ArgumentException("Anchor must be 89 bytes");
        var bytes = new byte[106];
        var historyBytes = history.ToByteArray();
        if (historyBytes.Length != 16) throw new ArgumentException("History must be 16 bytes");
        Array.Copy(historyBytes, 0, bytes, 0, 16);
        bytes[16] = 1; // TOKEN_ANCHOR
        Array.Copy(anchorBytes, 0, bytes, 17, 89);
        return new NativeCdcToken(bytes);
    }

    internal byte[] ToArray() => _bytes;

    internal Guid History => new(_bytes[0..16]);

    internal byte Kind => _bytes[16];

    internal ReadOnlySpan<byte> AnchorBytes => _bytes.AsSpan(17, 89);
}

/// <summary>CDC anchor layout (89 bytes) matching native Anchor.encode v2.</summary>
internal readonly record struct NativeCdcAnchor
{
    internal readonly ulong FirstSequence;
    internal readonly ulong LastSequence;
    internal readonly ulong EventCount;
    internal readonly Guid PreviousDigest;
    internal readonly Guid Digest;

    internal NativeCdcAnchor(byte[] bytes)
    {
        if (bytes.Length != 89) throw new ArgumentException("CDC anchor must be 89 bytes");
        if (bytes[0] != 2) throw new ArgumentException($"Unsupported anchor version {bytes[0]}");
        FirstSequence = BitConverter.ToUInt64(bytes, 1);
        LastSequence = BitConverter.ToUInt64(bytes, 9);
        EventCount = BitConverter.ToUInt64(bytes, 17);
        var prevDigest = new byte[16];
        var digest = new byte[16];
        Array.Copy(bytes, 25, prevDigest, 0, 16);
        Array.Copy(bytes, 57, digest, 0, 16);
        PreviousDigest = new Guid(prevDigest);
        Digest = new Guid(digest);
    }

    internal byte[] ToArray()
    {
        var bytes = new byte[89];
        bytes[0] = 2;
        BitConverter.TryWriteBytes(bytes.AsSpan(1), FirstSequence);
        BitConverter.TryWriteBytes(bytes.AsSpan(9), LastSequence);
        BitConverter.TryWriteBytes(bytes.AsSpan(17), EventCount);
        Array.Copy(PreviousDigest.ToByteArray(), 0, bytes, 25, 16);
        Array.Copy(Digest.ToByteArray(), 0, bytes, 57, 16);
        return bytes;
    }
}

/// <summary>CDC status record layout (56 bytes) matching native lattice_cdc_status_v1.</summary>
internal struct NativeCdcStatus
{
    internal byte RetentionMode;
    internal byte TrackingEnabled;
    internal byte AnchorsEnabled;
    internal byte CertifiedWhole;
    internal byte Reserved4;
    internal byte Reserved5;
    internal byte Reserved6;
    internal byte Reserved7;
    internal ulong RetentionValue;
    internal ulong LogicalFloor;
    internal ulong OldestSequence;
    internal ulong LastSequence;
    internal byte[] History;

    internal NativeCdcStatus(byte[] bytes)
    {
        if (bytes.Length != 56) throw new ArgumentException("CDC status must be 56 bytes");
        RetentionMode = bytes[0];
        TrackingEnabled = bytes[1];
        AnchorsEnabled = bytes[2];
        CertifiedWhole = bytes[3];
        Reserved4 = bytes[4];
        Reserved5 = bytes[5];
        Reserved6 = bytes[6];
        Reserved7 = bytes[7];
        RetentionValue = BitConverter.ToUInt64(bytes, 8);
        LogicalFloor = BitConverter.ToUInt64(bytes, 16);
        OldestSequence = BitConverter.ToUInt64(bytes, 24);
        LastSequence = BitConverter.ToUInt64(bytes, 32);
        History = bytes[40..56];
    }
}