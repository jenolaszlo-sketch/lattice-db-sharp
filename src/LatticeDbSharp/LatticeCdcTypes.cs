using System.Buffers.Binary;

namespace LatticeDbSharp;

/// <summary>CDC retention modes matching the native <c>lattice_changefeed_retention</c> enumeration.</summary>
public enum LatticeCdcRetention : byte
{
    /// <summary>The policy the database file records, or ALL if none.</summary>
    Default = 0,
    /// <summary>Keep every event.</summary>
    All = 1,
    /// <summary>Keep the newest <c>RetentionValue</c> events.</summary>
    Last = 2,
    /// <summary>Keep events committed within <c>RetentionValue</c> milliseconds.</summary>
    Age = 3,
    /// <summary>Disable changefeed and drop retained events.</summary>
    Off = 4,
}

/// <summary>CDC status reported by the native bridge for a database's changefeed.</summary>
public sealed record LatticeCdcStatus
{
    /// <summary>Gets the retention mode (1=all, 2=last, 3=age, 4=off).</summary>
    public byte RetentionMode { get; init; }

    /// <summary>Gets whether boundary tracking is enrolled.</summary>
    public bool TrackingEnrolled { get; init; }

    /// <summary>Gets whether anchors are enrolled.</summary>
    public bool AnchorsEnrolled { get; init; }

    /// <summary>Gets whether the retained history is certified whole from the floor.</summary>
    public bool CertifiedWhole { get; init; }

    /// <summary>Gets the retention value (events for LAST, or milliseconds for AGE).</summary>
    public ulong RetentionValue { get; init; }

    /// <summary>Gets the logical floor (the oldest retained position).</summary>
    public ulong LogicalFloor { get; init; }

    /// <summary>Gets the oldest event held, or 0 when none.</summary>
    public ulong OldestSequence { get; init; }

    /// <summary>Gets the last sequence assigned, or 0 when none.</summary>
    public ulong LastSequence { get; init; }

    /// <summary>Gets the 16-byte history identity, or zeros when unenrolled.</summary>
    public Guid History { get; init; }

    /// <summary>Decodes the native 56-byte status record into a managed representation.</summary>
    public static LatticeCdcStatus FromBytes(byte[] bytes)
    {
        if (bytes.Length != 56)
            throw new ArgumentException("CDC status must be exactly 56 bytes.", nameof(bytes));

        var history = new byte[16];
        Array.Copy(bytes, 40, history, 0, 16);

        return new LatticeCdcStatus
        {
            RetentionMode = bytes[0],
            TrackingEnrolled = bytes[1] != 0,
            AnchorsEnrolled = bytes[2] != 0,
            CertifiedWhole = bytes[3] != 0,
            RetentionValue = BitConverter.ToUInt64(bytes, 8),
            LogicalFloor = BitConverter.ToUInt64(bytes, 16),
            OldestSequence = BitConverter.ToUInt64(bytes, 24),
            LastSequence = BitConverter.ToUInt64(bytes, 32),
            History = new Guid(history),
        };
    }
}

/// <summary>CDC anchor record marking a verified boundary in the change feed (v2 format, 89 bytes).</summary>
public sealed record LatticeCdcAnchor
{
    /// <summary>Gets the first sequence covered by this anchor.</summary>
    public ulong FirstSequence { get; init; }

    /// <summary>Gets the last sequence covered by this anchor.</summary>
    public ulong LastSequence { get; init; }

    /// <summary>Gets the number of events covered by this anchor.</summary>
    public ulong EventCount { get; init; }

    /// <summary>Gets the digest of the predecessor anchor (or zeros for genesis).</summary>
    public Guid PreviousDigest { get; init; }

    /// <summary>Gets the digest of this anchor.</summary>
    public Guid Digest { get; init; }

    /// <summary>Decodes the native 89-byte v2 anchor record into a managed representation.</summary>
    public static LatticeCdcAnchor FromBytes(byte[] bytes)
    {
        if (bytes.Length != 89)
            throw new ArgumentException("CDC anchor must be exactly 89 bytes.", nameof(bytes));
        if (bytes[0] != 2)
            throw new ArgumentException($"CDC anchor version must be 2, got {bytes[0]}.", nameof(bytes));

        var previousDigest = new byte[16];
        var digest = new byte[16];
        Array.Copy(bytes, 25, previousDigest, 0, 16);
        Array.Copy(bytes, 57, digest, 0, 16);

        return new LatticeCdcAnchor
        {
            FirstSequence = BitConverter.ToUInt64(bytes, 1),
            LastSequence = BitConverter.ToUInt64(bytes, 9),
            EventCount = BitConverter.ToUInt64(bytes, 17),
            PreviousDigest = new Guid(previousDigest),
            Digest = new Guid(digest),
        };
    }

    /// <summary>Returns the raw 89-byte v2 representation for native interop.</summary>
    internal byte[] ToRawBytes()
    {
        var bytes = new byte[89];
        bytes[0] = 2; // ANCHOR_VERSION v2
        BitConverter.TryWriteBytes(bytes.AsSpan(1), FirstSequence);
        BitConverter.TryWriteBytes(bytes.AsSpan(9), LastSequence);
        BitConverter.TryWriteBytes(bytes.AsSpan(17), EventCount);
        PreviousDigest.ToByteArray().AsSpan().CopyTo(bytes.AsSpan(25));
        Digest.ToByteArray().AsSpan().CopyTo(bytes.AsSpan(57));
        return bytes;
    }
}

/// <summary>CDC token representing a verified read boundary (106 bytes: history[16], kind[1], anchor[89]).</summary>
public sealed record LatticeCdcToken
{
    /// <summary>Gets the 16-byte history identity.</summary>
    public Guid History { get; }

    /// <summary>Gets the token kind (0=origin, 1=anchor).</summary>
    public byte Kind { get; }

    private readonly byte[] _bytes;

    /// <summary>Creates a token from the raw 106-byte representation.</summary>
    public LatticeCdcToken(byte[] bytes)
    {
        if (bytes.Length != 106)
            throw new ArgumentException("CDC token must be exactly 106 bytes.", nameof(bytes));
        _bytes = (byte[])bytes.Clone();
        var history = new byte[16];
        Array.Copy(_bytes, 0, history, 0, 16);
        History = new Guid(history);
        Kind = _bytes[16];
    }

    /// <summary>Creates an origin token for the specified history (position 0, no anchor).</summary>
    public static LatticeCdcToken Origin(Guid history)
    {
        var bytes = new byte[106];
        history.ToByteArray().AsSpan().CopyTo(bytes);
        bytes[16] = 0; // TOKEN_KIND_ORIGIN
        return new LatticeCdcToken(bytes);
    }

    /// <summary>Creates an anchor token for the specified history and anchor bytes.</summary>
    public static LatticeCdcToken FromAnchor(Guid history, LatticeCdcAnchor anchor)
    {
        var bytes = new byte[106];
        history.ToByteArray().AsSpan().CopyTo(bytes);
        bytes[16] = 1; // TOKEN_KIND_ANCHOR
        anchor.ToRawBytes().AsSpan().CopyTo(bytes.AsSpan(17));
        return new LatticeCdcToken(bytes);
    }

    /// <summary>Returns the raw 106-byte representation for native interop.</summary>
    internal byte[] ToRawBytes() => (byte[])_bytes.Clone();
}

/// <summary>Exception raised when a native CDC operation fails.</summary>
public class LatticeCdcException : Exception
{
    /// <summary>Gets the managed CDC error classification.</summary>
    public LatticeCdcError Error { get; }

    /// <summary>Gets the operation that failed.</summary>
    public string Operation { get; }

    /// <summary>Gets the raw native error code, or 0 when unavailable.</summary>
    public int NativeCode { get; }

    /// <summary>Creates a CDC exception.</summary>
    public LatticeCdcException(LatticeCdcError error, string operation, int nativeCode = 0, string? message = null, Exception? inner = null)
        : base(message ?? $"CDC {operation}: {error}", inner)
    {
        Error = error;
        Operation = operation;
        NativeCode = nativeCode;
    }
}

/// <summary>Managed CDC error classification matching the native CDC result-code domain.</summary>
public enum LatticeCdcError
{
    /// <summary>The read reached the validated tail.</summary>
    Empty = 1,
    /// <summary>The requested anchor was not found.</summary>
    None = 2,
    /// <summary>An invalid argument was supplied.</summary>
    Argument = -1,
    /// <summary>The feature is not supported.</summary>
    Unsupported = -2,
    /// <summary>CDC is not enabled on this database.</summary>
    Disabled = -3,
    /// <summary>The database is not enrolled for CDC.</summary>
    Unenrolled = -4,
    /// <summary>A sequence gap was detected.</summary>
    Gap = -5,
    /// <summary>An invalid position was supplied.</summary>
    Position = -6,
    /// <summary>The output buffer is too small.</summary>
    Size = -7,
    /// <summary>The requested anchor was not found.</summary>
    MissingAnchor = -8,
    /// <summary>The token does not match the history or anchor.</summary>
    Mismatch = -9,
    /// <summary>The history identity is invalid.</summary>
    History = -10,
    /// <summary>Data corruption was detected.</summary>
    Corrupt = -11,
    /// <summary>The resource is busy.</summary>
    Busy = -12,
    /// <summary>The database was opened read-only.</summary>
    ReadOnly = -13,
    /// <summary>An I/O error occurred.</summary>
    Io = -14,
    /// <summary>Out of memory.</summary>
    Memory = -15,
    /// <summary>Protocol violation or unknown error (fail closed).</summary>
    Protocol = -16,
}
