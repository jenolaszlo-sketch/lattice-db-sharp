using System.Text;
using System.Runtime.CompilerServices;
using LatticeDbSharp.Interop;

namespace LatticeDbSharp;

/// <summary>Thread-safe borrowed service. CDC operations require an admitted feed open.</summary>
public sealed class LatticeChangeFeed
{
    private readonly LatticeDatabase _database;

    internal LatticeChangeFeed(LatticeDatabase database)
    {
        _database = database;
    }

    /// <summary>Check the loaded module independently of database enrollment.</summary>
    public LatticeChangeFeedCapabilities Capabilities => (LatticeChangeFeedCapabilities)LatticeNative.CdcCapabilities;

    /// <summary>Observe policy, tracking and logical boundaries without advancing.</summary>
    public LatticeChangeFeedStatus GetStatus()
    {
        _database.EnsureCdcCapability();
        var statusBytes = new byte[56];
        var code = NativeMethods.CdcStatus(_database.GetHandle(), statusBytes);
        NativeCdcErrorMap.ThrowIfFailed(code, "cdc/status");
        var s = new NativeCdcStatus(statusBytes);
        var history = new Guid(s.History);
        var retention = new LatticeChangeRetention((LatticeChangeRetentionMode)s.RetentionMode, s.RetentionValue);
        return new LatticeChangeFeedStatus(
            history,
            retention,
            s.TrackingEnabled != 0,
            s.AnchorsEnabled != 0,
            s.CertifiedWhole != 0,
            s.LogicalFloor,
            s.OldestSequence == 0 ? null : s.OldestSequence,
            s.LastSequence);
    }

    /// <summary>Greatest retained anchor at or before the argument, null if absent.</summary>
    public LatticeChangeAnchor? FindAnchor(ulong atOrBefore = ulong.MaxValue)
    {
        _database.EnsureCdcCapability();
        var anchorBytes = new byte[89];
        var code = NativeMethods.CdcAnchor(_database.GetHandle(), atOrBefore, anchorBytes);
        if (code == 2) return null; // NONE
        NativeCdcErrorMap.ThrowIfFailed(code, "cdc/anchor");
        var a = new NativeCdcAnchor(anchorBytes);
        return new LatticeChangeAnchor(a.FirstSequence, a.LastSequence, a.EventCount,
            a.PreviousDigest.ToString(), a.Digest.ToString());
    }

    /// <summary>Scan retained history synchronously. Throws on incomplete coverage or corruption.</summary>
    public void Audit()
    {
        _database.EnsureCdcCapability();
        var code = NativeMethods.CdcAudit(_database.GetHandle());
        NativeCdcErrorMap.ThrowIfFailed(code, "cdc/audit");
    }

    /// <summary>Validate provenance, retention and exact anchor. Does not advance or pin history.</summary>
    public void Verify(LatticeChangeToken token)
    {
        _database.EnsureCdcCapability();
        var tokenBytes = Convert.FromBase64String(token.Encode());
        var code = NativeMethods.CdcVerify(_database.GetHandle(), tokenBytes);
        NativeCdcErrorMap.ThrowIfFailed(code, "cdc/verify");
    }

    /// <summary>Verified origin. Fails when continuity from sequence zero is unavailable.</summary>
    public LatticeChangeToken Origin()
    {
        _database.EnsureCdcCapability();
        var status = GetStatus();
        var nativeToken = NativeCdcToken.Origin(status.History);
        var publicToken = ToPublicToken(nativeToken, Guid.Empty);
        Verify(publicToken);
        return publicToken;
    }

    /// <summary>Verified tail or origin for empty history. Snapshot use requires writer exclusion.</summary>
    public LatticeChangeToken CaptureTail()
    {
        _database.EnsureCdcCapability();
        var status = GetStatus();
        LatticeChangeToken publicToken;
        if (status.Last == 0)
        {
            var nativeToken = NativeCdcToken.Origin(status.History);
            publicToken = ToPublicToken(nativeToken, Guid.Empty);
        }
        else
        {
            var anchor = FindAnchor(ulong.MaxValue) ?? throw new LatticeChangeFeedException(
                LatticeChangeError.MissingAnchor, "cdc/capture-tail", 0, "No anchor found for non-empty history.");
            var anchorBytes = new byte[89];
            anchorBytes[0] = 2;
            BitConverter.TryWriteBytes(anchorBytes.AsSpan(1), anchor.First);
            BitConverter.TryWriteBytes(anchorBytes.AsSpan(9), anchor.Last);
            BitConverter.TryWriteBytes(anchorBytes.AsSpan(17), anchor.Count);
            var prevDigest = new byte[16];
            var digest = new byte[16];
            if (Guid.TryParse(anchor.PreviousDigest, out var pg)) Array.Copy(pg.ToByteArray(), 0, prevDigest, 0, 16);
            if (Guid.TryParse(anchor.Digest, out var dg)) Array.Copy(dg.ToByteArray(), 0, digest, 0, 16);
            Array.Copy(prevDigest, 0, anchorBytes, 25, 16);
            Array.Copy(digest, 0, anchorBytes, 57, 16);
            var nativeToken = NativeCdcToken.Anchor(status.History, anchorBytes);
            publicToken = ToPublicToken(nativeToken, Guid.Empty);
        }
        Verify(publicToken);
        return publicToken;
    }

    /// <summary>Apply configured retention on a writable handle. May expire readers. Returns events removed.</summary>
    public ulong Trim()
    {
        _database.EnsureCdcCapability();
        ulong removed;
        var code = NativeMethods.CdcTrim(_database.GetHandle(), out removed);
        NativeCdcErrorMap.ThrowIfFailed(code, "cdc/trim");
        return removed;
    }

    /// <summary>Synchronously verify both bounds, acquire a counted lease and start strictly after after.</summary>
    public LatticeChangeReader CreateReader(LatticeChangeToken after, LatticeChangeReaderOptions? options = null)
    {
        _database.EnsureCdcCapability();
        return new LatticeChangeReader(_database, after, options ?? new LatticeChangeReaderOptions());
    }

    /// <summary>Cold, repeatable. Each enumeration owns a reader, waits across Empty and finishes at End.</summary>
    public IAsyncEnumerable<LatticeChangeBatch> ReadAllAsync(LatticeChangeToken after,
        LatticeChangeReaderOptions? options = null, CancellationToken cancellationToken = default)
    {
        return ReadAllAsyncImpl(after, options, cancellationToken);
    }

    private async IAsyncEnumerable<LatticeChangeBatch> ReadAllAsyncImpl(LatticeChangeToken after,
        LatticeChangeReaderOptions? options, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var reader = CreateReader(after, options);
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var read = reader.TryRead();
            if (read.Kind == LatticeChangeReadKind.Batch && read.Batch is { } batch)
            {
                yield return batch;
            }
            else if (read.Kind == LatticeChangeReadKind.End)
            {
                yield break;
            }
            else // Empty
            {
                await reader.ReadNextAsync(cancellationToken);
            }
        }
    }

    /// <summary>Reserve an ID and start one asynchronous loop. Observe Completion for startup and handler faults.</summary>
    public LatticeChangeSubscription Subscribe(Func<LatticeChangeBatch, CancellationToken, ValueTask> handler,
        LatticeChangeSubscriptionOptions options)
    {
        _database.EnsureCdcCapability();
        return new LatticeChangeSubscription(_database, handler, options);
    }

    internal static LatticeChangeToken ToPublicToken(NativeCdcToken native, Guid generation)
    {
        var history = native.History;
        var kind = native.Kind;
        var position = new LatticeChangePosition(history, generation, 0); // sequence not stored in native token
        if (kind == 0)
        {
            return new LatticeChangeToken(position, null);
        }
        var anchorBytes = native.AnchorBytes.ToArray();
        var anchor = new NativeCdcAnchor(anchorBytes);
        var publicAnchor = new LatticeChangeAnchor(anchor.FirstSequence, anchor.LastSequence, anchor.EventCount,
            anchor.PreviousDigest.ToString(), anchor.Digest.ToString());
        return new LatticeChangeToken(position, publicAnchor);
    }
}

/// <summary>Single-consumer lease. No parallel operations. No implicit durable progress.</summary>
public sealed class LatticeChangeReader : IAsyncDisposable, IDisposable
{
    private readonly LatticeDatabase _database;
    private readonly LatticeChangeReaderOptions _options;
    private LatticeChangeToken _cursor;
    private bool _disposed;
    private bool _readActive;

    internal LatticeChangeReader(LatticeDatabase database, LatticeChangeToken after, LatticeChangeReaderOptions options)
    {
        _database = database;
        _options = options;
        _cursor = after;
    }

    /// <summary>Last delivered token or initial lower bound. Safe immutable snapshot.</summary>
    public LatticeChangeToken Cursor => _cursor;

    /// <summary>One synchronous guarded attempt without waiting for future commits.</summary>
    public LatticeChangeRead TryRead()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_readActive) throw new InvalidOperationException("A read is already in progress.");

        _readActive = true;
        try
        {
            var read = ReadInternal(_cursor);
            if (read.Kind == LatticeChangeReadKind.Batch && read.Batch is { } batch)
            {
                _cursor = batch.ResumeToken;
            }
            return read;
        }
        finally
        {
            _readActive = false;
        }
    }

    private LatticeChangeRead ReadInternal(LatticeChangeToken token)
    {
        var tokenBytes = Convert.FromBase64String(token.Encode());
        var dst = new byte[_options.MaxBytes];
        ulong used;
        var code = NativeMethods.CdcRead(
            _database.GetHandle(),
            tokenBytes,
            (ulong)_options.MaxEvents,
            dst,
            (ulong)_options.MaxBytes,
            out used);

        if (code == 1) // EMPTY
        {
            return new LatticeChangeRead { Kind = LatticeChangeReadKind.Empty };
        }
        if (code == 2) // NONE - shouldn't happen for verified token
        {
            throw new LatticeChangeFeedException(LatticeChangeError.Gap, "cdc/read", code);
        }
        if (code == -5) // GAP
        {
            throw new LatticeChangeFeedGapException(
                new LatticeChangePosition(token.Position.History, token.Position.Generation, token.Position.Sequence),
                null);
        }
        NativeCdcErrorMap.ThrowIfFailed(code, "cdc/read");

        var batchBytes = dst.AsSpan(0, (int)used);
        var batch = DecodeBatch(batchBytes, token);
        return new LatticeChangeRead { Kind = LatticeChangeReadKind.Batch, Batch = batch };
    }

    private LatticeChangeBatch DecodeBatch(ReadOnlySpan<byte> bytes, LatticeChangeToken token)
    {
        if (bytes.Length < 89) throw new InvalidDataException("Batch too short for anchor");
        var anchor = new NativeCdcAnchor(bytes[..89].ToArray());
        var anchorObj = new LatticeChangeAnchor(anchor.FirstSequence, anchor.LastSequence, anchor.EventCount,
            anchor.PreviousDigest.ToString(), anchor.Digest.ToString());
        var events = new List<LatticeChangeEvent>();
        var pos = 89;
        var remainingEvents = anchor.EventCount;
        while (remainingEvents > 0 && pos < bytes.Length)
        {
            if (pos + 17 > bytes.Length) throw new InvalidDataException("Truncated event frame");
            var sequence = BitConverter.ToUInt64(bytes[pos..]);
            var op = (LatticeChangeOperation)bytes[pos + 8];
            var id = BitConverter.ToUInt64(bytes[(pos + 9)..]);
            pos += 17;

            LatticeNodeId? source = null;
            LatticeNodeId? target = null;
            if (op == LatticeChangeOperation.EdgeInsert || op == LatticeChangeOperation.EdgeDelete)
            {
                if (pos + 16 > bytes.Length) throw new InvalidDataException("Truncated edge endpoints");
                source = new LatticeNodeId(BitConverter.ToUInt64(bytes[pos..]));
                target = new LatticeNodeId(BitConverter.ToUInt64(bytes[(pos + 8)..]));
                pos += 16;
            }

            string? name = null;
            if (op != LatticeChangeOperation.NodeInsert && op != LatticeChangeOperation.NodeDelete)
            {
                if (pos + 4 > bytes.Length) throw new InvalidDataException("Truncated text length");
                var textLen = BitConverter.ToUInt32(bytes[pos..]);
                pos += 4;
                if (pos + textLen > bytes.Length) throw new InvalidDataException("Truncated text");
                name = Encoding.UTF8.GetString(bytes[pos..(pos + (int)textLen)]);
                pos += (int)textLen;
            }

            LatticeChangeValue? oldValue = null;
            LatticeChangeValue? newValue = null;
            bool isProperty = op == LatticeChangeOperation.NodePropertySet
                || op == LatticeChangeOperation.NodePropertyRemove
                || op == LatticeChangeOperation.EdgePropertySet
                || op == LatticeChangeOperation.EdgePropertyRemove;
            if (isProperty)
            {
                oldValue = DecodeValue(bytes, ref pos);
                newValue = DecodeValue(bytes, ref pos);
            }

            bool isNode = op >= LatticeChangeOperation.NodeInsert && op <= LatticeChangeOperation.NodePropertyRemove;
            bool isEdge = op >= LatticeChangeOperation.EdgeInsert && op <= LatticeChangeOperation.EdgePropertyRemove;

            events.Add(new LatticeChangeEvent(sequence, op,
                isNode ? new LatticeNodeId(id) : null,
                isEdge ? new LatticeEdgeId(id) : null,
                source, target, name, oldValue, newValue));
            remainingEvents--;
        }

        var nativeResumeToken = NativeCdcToken.Anchor(token.Position.History, anchor.ToArray());
        var publicResumeToken = LatticeChangeFeed.ToPublicToken(nativeResumeToken, token.Position.Generation);
        return new LatticeChangeBatch
        {
            Events = events,
            Anchor = anchorObj,
            ResumeToken = publicResumeToken
        };
    }

    private LatticeChangeValue DecodeValue(ReadOnlySpan<byte> bytes, ref int pos)
    {
        if (pos >= bytes.Length) throw new InvalidDataException("Unexpected end of value");
        var tag = bytes[pos++];
        switch (tag)
        {
            case 0:
                return new LatticeChangeValue(LatticeChangeValueKind.Recorded, LatticeValue.Null);
            case 1:
                return new LatticeChangeValue(LatticeChangeValueKind.Recorded, LatticeValue.From(bytes[pos++] != 0));
            case 2:
                return new LatticeChangeValue(LatticeChangeValueKind.Recorded, LatticeValue.From(BitConverter.ToInt64(bytes[pos..(pos += 8)])));
            case 3:
                return new LatticeChangeValue(LatticeChangeValueKind.Recorded, LatticeValue.From(BitConverter.ToDouble(bytes[pos..(pos += 8)])));
            case 4:
            case 5:
                {
                    if (pos + 4 > bytes.Length) throw new InvalidDataException("Truncated string/bytes length");
                    var len = BitConverter.ToUInt32(bytes[pos..(pos += 4)]);
                    if (pos + len > bytes.Length) throw new InvalidDataException("Truncated string/bytes");
                    var data = bytes[pos..(pos + (int)len)].ToArray();
                    pos += (int)len;
                    var val = tag == 4
                        ? LatticeValue.From(Encoding.UTF8.GetString(data))
                        : LatticeValue.From(data);
                    return new LatticeChangeValue(LatticeChangeValueKind.Recorded, val);
                }
            case 6:
                {
                    if (pos + 4 > bytes.Length) throw new InvalidDataException("Truncated vector dimensions");
                    var dims = BitConverter.ToUInt32(bytes[pos..(pos += 4)]);
                    var total = (int)dims * 4;
                    if (pos + total > bytes.Length) throw new InvalidDataException("Truncated vector");
                    var vec = new float[dims];
                    for (int i = 0; i < dims; i++)
                    {
                        vec[i] = BitConverter.ToSingle(bytes[pos..(pos += 4)]);
                    }
                    return new LatticeChangeValue(LatticeChangeValueKind.Recorded, LatticeValue.From(vec));
                }
            case 7:
                {
                    if (pos + 4 > bytes.Length) throw new InvalidDataException("Truncated list count");
                    var count = BitConverter.ToUInt32(bytes[pos..(pos += 4)]);
                    var items = new LatticeValue[count];
                    for (uint i = 0; i < count; i++)
                    {
                        var cv = DecodeValue(bytes, ref pos);
                        items[i] = cv.Value;
                    }
                    return new LatticeChangeValue(LatticeChangeValueKind.Recorded, LatticeValue.From(items));
                }
            case 8:
                {
                    if (pos + 4 > bytes.Length) throw new InvalidDataException("Truncated map count");
                    var count = BitConverter.ToUInt32(bytes[pos..(pos += 4)]);
                    var dict = new Dictionary<string, LatticeValue>(StringComparer.Ordinal);
                    for (uint i = 0; i < count; i++)
                    {
                        if (pos + 4 > bytes.Length) throw new InvalidDataException("Truncated map key length");
                        var keyLen = BitConverter.ToUInt32(bytes[pos..(pos += 4)]);
                        if (pos + keyLen > bytes.Length) throw new InvalidDataException("Truncated map key");
                        var key = Encoding.UTF8.GetString(bytes[pos..(pos + (int)keyLen)]);
                        pos += (int)keyLen;
                        var cv = DecodeValue(bytes, ref pos);
                        dict[key] = cv.Value;
                    }
                    return new LatticeChangeValue(LatticeChangeValueKind.Recorded, LatticeValue.From(dict));
                }
            default:
                throw new InvalidDataException($"Unknown value tag {tag}");
        }
    }

    /// <summary>Wait until Batch or End. Native steps run synchronously. Only idle delays are asynchronous.</summary>
    public async ValueTask<LatticeChangeRead> ReadNextAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_readActive) throw new InvalidOperationException("A read is already in progress.");

        var delay = _options.MinDelay;
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var read = TryRead();
            if (read.Kind != LatticeChangeReadKind.Empty) return read;
            await Task.Delay(delay, cancellationToken);
            delay = delay * 2 > _options.MaxDelay ? _options.MaxDelay : delay * 2;
        }
    }

    /// <summary>Release idle lease. Reject if a read is active.</summary>
    public void Dispose()
    {
        if (_disposed) return;
        if (_readActive) throw new InvalidOperationException("Cannot dispose while a read is active.");
        _disposed = true;
    }

    /// <summary>Cancel waits, await the active attempt and release exactly once.</summary>
    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        while (_readActive)
        {
            await Task.Delay(1);
        }
        _disposed = true;
    }
}