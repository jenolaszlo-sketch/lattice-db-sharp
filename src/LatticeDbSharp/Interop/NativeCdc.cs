using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;

namespace LatticeDbSharp.Interop;

/// <summary>CDC capability bitmask matching the native v1 specification.</summary>
[Flags]
internal enum NativeCdcCapabilities : ulong
{
    None = 0,
    Enrollment = 1,      // bit 0
    Status = 2,          // bit 1
    Anchors = 4,         // bit 2
    Verification = 8,    // bit 3
    Transactions = 16,   // bit 4
    Trim = 32,           // bit 5
    DigestV2 = 64,       // bit 6
    RequiredMask = 0x7F, // low seven bits must all be present
}

/// <summary>CDC status record layout (56 bytes) matching native lattice_cdc_status_v1.</summary>
[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal unsafe struct NativeCdcStatus
{
    internal byte RetentionMode;          // 0
    internal byte TrackingEnabled;        // 1
    internal byte AnchorsEnabled;         // 2
    internal byte CertifiedWhole;         // 3
    internal byte Reserved4;              // 4
    internal byte Reserved5;              // 5
    internal byte Reserved6;              // 6
    internal byte Reserved7;              // 7
    internal ulong RetentionValue;        // 8..15
    internal ulong LogicalFloor;          // 16..23
    internal ulong OldestSequence;        // 24..31
    internal ulong LastSequence;          // 32..39
    internal fixed byte History[16];      // 40..55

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
        fixed (byte* history = History)
        fixed (byte* src = bytes)
        {
            Buffer.MemoryCopy(src + 40, history, 16, 16);
        }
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
        var historyBytes = history.ToByteArray(); // RFC4122 network order
        if (historyBytes.Length != 16) throw new ArgumentException("History must be 16 bytes");
        Array.Copy(historyBytes, 0, bytes, 0, 16);
        bytes[16] = 0; // TOKEN_ORIGIN
        // bytes 17..105 remain zero for origin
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

    internal byte Kind => _bytes[16]; // 0 = origin, 1 = anchor

    internal ReadOnlySpan<byte> AnchorBytes => _bytes.AsSpan(17, 89);
}

/// <summary>CDC anchor layout (89 bytes) matching native Anchor.encode v2.</summary>
internal class NativeCdcAnchor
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

    internal NativeCdcAnchor(ulong first, ulong last, ulong count, Guid previousDigest, Guid digest)
    {
        FirstSequence = first;
        LastSequence = last;
        EventCount = count;
        PreviousDigest = previousDigest;
        Digest = digest;
    }

    internal byte[] ToArray()
    {
        var bytes = new byte[89];
        bytes[0] = 2; // ANCHOR_VERSION v2
        BitConverter.TryWriteBytes(bytes.AsSpan(1), FirstSequence);
        BitConverter.TryWriteBytes(bytes.AsSpan(9), LastSequence);
        BitConverter.TryWriteBytes(bytes.AsSpan(17), EventCount);
        Array.Copy(PreviousDigest.ToByteArray(), 0, bytes, 25, 16);
        Array.Copy(Digest.ToByteArray(), 0, bytes, 57, 16);
        return bytes;
    }
}

/// <summary>Internal CDC error codes matching the native CDC domain.</summary>
internal enum NativeCdcError
{
    Ok = 0,
    Empty = 1,
    None = 2,
    Argument = -1,
    Unsupported = -2,
    Disabled = -3,
    Unenrolled = -4,
    Gap = -5,
    Position = -6,
    Size = -7,
    MissingAnchor = -8,
    Mismatch = -9,
    History = -10,
    Corrupt = -11,
    Busy = -12,
    ReadOnly = -13,
    Io = -14,
    Memory = -15,
    Protocol = -16,
}

/// <summary>Maps native CDC return codes to internal NativeCdcError.</summary>
internal static class NativeCdcErrorMap
{
    internal static NativeCdcError Map(int code)
    {
        return code switch
        {
            0 => throw new ArgumentException("OK should not map to error"),
            1 => throw new ArgumentException("EMPTY handled separately"),
            2 => throw new ArgumentException("NONE handled separately"),
            -1 => NativeCdcError.Argument,
            -2 => NativeCdcError.Unsupported,
            -3 => NativeCdcError.Disabled,
            -4 => NativeCdcError.Unenrolled,
            -5 => NativeCdcError.Gap,
            -6 => NativeCdcError.Position,
            -7 => NativeCdcError.Size,
            -8 => NativeCdcError.MissingAnchor,
            -9 => NativeCdcError.Mismatch,
            -10 => NativeCdcError.History,
            -11 => NativeCdcError.Corrupt,
            -12 => NativeCdcError.Busy,
            -13 => NativeCdcError.ReadOnly,
            -14 => NativeCdcError.Io,
            -15 => NativeCdcError.Memory,
            -16 => NativeCdcError.Protocol,
            _ => NativeCdcError.Protocol,
        };
    }

    internal static void ThrowIfFailed(int code, string operation)
    {
        if (code == 0) return; // OK
        if (code == 1) throw new NativeCdcException(NativeCdcError.Empty, operation, code, "Read reached validated tail (EMPTY).");
        if (code == 2) throw new NativeCdcException(NativeCdcError.None, operation, code, "Anchor not found (NONE).");
        throw new NativeCdcException(Map(code), operation, code);
    }
}

/// <summary>Exception for native CDC interop failures.</summary>
internal sealed class NativeCdcException : Exception
{
    internal NativeCdcError Error { get; }
    internal string Operation { get; }
    internal int NativeCode { get; }

    internal NativeCdcException(NativeCdcError error, string operation, int? nativeCode, string? message = null, Exception? inner = null)
        : base(message ?? $"{operation}: {error}", inner)
    {
        Error = error;
        Operation = operation;
        NativeCode = nativeCode.GetValueOrDefault();
    }
}



