using System.Text;

namespace LatticeDbSharp;

/// <summary>Stored policy. Age uses milliseconds. Off describes status only.</summary>
public enum LatticeChangeRetentionMode { All = 1, Last = 2, Age = 3, Off = 4 }

/// <summary>All requires zero, Last/Age a positive value. No live policy changes.</summary>
public sealed record LatticeChangeRetention(LatticeChangeRetentionMode Mode, ulong Value = 0);

/// <summary>Zero when the approved legacy profile has no extension.</summary>
[Flags]
public enum LatticeChangeFeedCapabilities : ulong
{
    None = 0,
    Enrollment = 1,
    Status = 2,
    Anchors = 4,
    Verification = 8,
    Transactions = 16,
    Trim = 32,
    DigestV2 = 64
}

/// <summary>One instantaneous observation. Oldest is absent if empty. Last includes trimmed history.</summary>
public sealed record LatticeChangeFeedStatus(
    Guid History,
    LatticeChangeRetention Retention,
    bool Tracking,
    bool Anchors,
    bool WholeFloor,
    ulong Floor,
    ulong? Oldest,
    ulong Last);

/// <summary>Exclusive lower bound. Compare sequence only within identical history and generation.</summary>
public readonly record struct LatticeChangePosition(Guid History, Guid Generation, ulong Sequence);

/// <summary>Native v2 certificate. Both digests are 64 lowercase hex characters.</summary>
public sealed record LatticeChangeAnchor(ulong First, ulong Last, ulong Count, string PreviousDigest, string Digest);

/// <summary>Origin has no anchor. Every positive position requires the exact v2 certificate.</summary>
public sealed record LatticeChangeToken(LatticeChangePosition Position, LatticeChangeAnchor? Anchor)
{
    /// <summary>Emit canonical v1 persistence form. Invalid fields throw FormatException.</summary>
    public string Encode()
    {
        var bytes = new byte[106];
        var historyBytes = Position.History.ToByteArray();
        Array.Copy(historyBytes, 0, bytes, 0, 16);
        var genBytes = Position.Generation.ToByteArray();
        Array.Copy(genBytes, 0, bytes, 16, 16);
        BitConverter.TryWriteBytes(bytes.AsSpan(32), Position.Sequence);
        if (Anchor is { } a)
        {
            bytes[40] = 1;
            var anchorBytes = new byte[89];
            anchorBytes[0] = 2;
            BitConverter.TryWriteBytes(anchorBytes.AsSpan(1), a.First);
            BitConverter.TryWriteBytes(anchorBytes.AsSpan(9), a.Last);
            BitConverter.TryWriteBytes(anchorBytes.AsSpan(17), a.Count);
            var prev = new byte[16];
            var dig = new byte[16];
            if (Guid.TryParse(a.PreviousDigest, out var pg)) Array.Copy(pg.ToByteArray(), 0, prev, 0, 16);
            if (Guid.TryParse(a.Digest, out var dg)) Array.Copy(dg.ToByteArray(), 0, dig, 0, 16);
            Array.Copy(prev, 0, anchorBytes, 25, 16);
            Array.Copy(dig, 0, anchorBytes, 57, 16);
            Array.Copy(anchorBytes, 0, bytes, 41, 89);
        }
        return Convert.ToBase64String(bytes);
    }

    /// <summary>Strict structural decode. FormatException on malformed input. Still requires live verification.</summary>
    public static LatticeChangeToken Parse(string encoded)
    {
        var bytes = Convert.FromBase64String(encoded);
        if (bytes.Length != 106) throw new FormatException("Token must be 106 bytes decoded");
        var history = new Guid(bytes[0..16]);
        var generation = new Guid(bytes[16..32]);
        var sequence = BitConverter.ToUInt64(bytes, 32);
        LatticeChangeAnchor? anchor = null;
        if (bytes[40] == 1)
        {
            var ab = bytes[41..130];
            if (ab.Length != 89) throw new FormatException("Invalid anchor length");
            anchor = new LatticeChangeAnchor(
                BitConverter.ToUInt64(ab, 1),
                BitConverter.ToUInt64(ab, 9),
                BitConverter.ToUInt64(ab, 17),
                new Guid(ab[25..41]).ToString(),
                new Guid(ab[57..73]).ToString());
        }
        return new LatticeChangeToken(new LatticeChangePosition(history, generation, sequence), anchor);
    }
}

/// <summary>Native graph net-effect codes. No vector or schema case.</summary>
public enum LatticeChangeOperation : byte
{
    NodeInsert = 1,
    NodeDelete = 2,
    NodeLabelAdd = 3,
    NodeLabelRemove = 4,
    NodePropertySet = 5,
    NodePropertyRemove = 6,
    EdgeInsert = 7,
    EdgeDelete = 8,
    EdgePropertySet = 9,
    EdgePropertyRemove = 10,
}

internal static class LatticeChangeOperationExtensions
{
    internal static bool IsNode(this LatticeChangeOperation op) =>
        op >= LatticeChangeOperation.NodeInsert && op <= LatticeChangeOperation.NodePropertyRemove;

    internal static bool IsEdge(this LatticeChangeOperation op) =>
        op >= LatticeChangeOperation.EdgeInsert && op <= LatticeChangeOperation.EdgePropertyRemove;

    internal static bool IsProperty(this LatticeChangeOperation op) =>
        op == LatticeChangeOperation.NodePropertySet ||
        op == LatticeChangeOperation.NodePropertyRemove ||
        op == LatticeChangeOperation.EdgePropertySet ||
        op == LatticeChangeOperation.EdgePropertyRemove;
}

/// <summary>Recorded includes native null. A summary-shaped value cannot certify the original.</summary>
public enum LatticeChangeValueKind { Recorded, PossibleOmission }

/// <summary>Exact feed representation, potentially a summary, never a lazy database lookup.</summary>
public sealed record LatticeChangeValue(LatticeChangeValueKind Kind, LatticeValue Value);

/// <summary>Exactly one entity ID. Source and target only on edge insert/delete.
/// Name means label, relationship type or property key. Property events carry both value slots.</summary>
public sealed record LatticeChangeEvent(
    ulong Sequence,
    LatticeChangeOperation Operation,
    LatticeNodeId? Node,
    LatticeEdgeId? Edge,
    LatticeNodeId? Source,
    LatticeNodeId? Target,
    string? Name,
    LatticeChangeValue? OldValue,
    LatticeChangeValue? NewValue);

/// <summary>Detached nonempty certified transaction. Internal construction only.</summary>
public sealed class LatticeChangeBatch
{
    /// <summary>Immutable view in strictly increasing sequence order.</summary>
    public IReadOnlyList<LatticeChangeEvent> Events { get; internal init; } = [];

    /// <summary>Inclusive first sequence, exclusive-resume last sequence and native digest.</summary>
    public LatticeChangeAnchor Anchor { get; internal init; } = new(0, 0, 0, "", "");

    /// <summary>Persist only after processing all required effects.</summary>
    public LatticeChangeToken ResumeToken { get; internal init; } = new(new LatticeChangePosition(Guid.Empty, Guid.Empty, 0), null);
}

/// <summary>Empty means caught up for now. End means inclusive upper bound reached.</summary>
public enum LatticeChangeReadKind { Batch, Empty, End }

/// <summary>Only Batch has a non-null value. Internal construction prevents contradictory states.</summary>
public sealed class LatticeChangeRead
{
    /// <summary>Discriminant of this attempt.</summary>
    public LatticeChangeReadKind Kind { get; internal init; }

    /// <summary>One complete transaction when available.</summary>
    public LatticeChangeBatch? Batch { get; internal init; }
}

/// <summary>Immutable limits copied at entry. Defaults are policy choices, not measurements.</summary>
public sealed record LatticeChangeReaderOptions
{
    /// <summary>Optional existing inclusive upper certificate, same lineage and at or after start.</summary>
    public LatticeChangeToken? Through { get; init; }

    /// <summary>Whole-transaction ceiling, 1..65536.</summary>
    public int MaxEvents { get; init; } = 4096;

    /// <summary>Maximum encoded bytes including anchor, 128..67108864.</summary>
    public int MaxBytes { get; init; } = 4194304;

    /// <summary>Delay after first empty attempt. Must be at least one millisecond.</summary>
    public TimeSpan MinDelay { get; init; } = TimeSpan.FromMilliseconds(25);

    /// <summary>Delay ceiling from MinDelay through one minute.</summary>
    public TimeSpan MaxDelay { get; init; } = TimeSpan.FromSeconds(1);
}