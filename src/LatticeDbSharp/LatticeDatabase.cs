using System.Runtime.InteropServices;
using LatticeDbSharp.Interop;

namespace LatticeDbSharp;

/// <summary>An owned connection to an embedded LatticeDB database.</summary>
public sealed class LatticeDatabase : IDisposable
{
    private readonly object gate = new();
    private readonly SafeLatticeDatabaseHandle handle;
    private int activeTransactions;
    private int activeQueries;
    private int activeCdcLeases;
    private bool closeStarted;
    private bool closed;

    private LatticeDatabase(string path, SafeLatticeDatabaseHandle handle)
    {
        Path = path;
        this.handle = handle;
    }

    /// <summary>The normalized database path, or <c>:memory:</c>.</summary>
    public string Path { get; }

    /// <summary>Gets whether this managed owner has completed native close.</summary>
    public bool IsClosed
    {
        get
        {
            lock (gate)
            {
                return closed;
            }
        }
    }

    /// <summary>Opens a file-backed database.</summary>
    public static LatticeDatabase Open(string path, LatticeDatabaseOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        NativeText.ValidateNullTerminated(path, nameof(path));

        var normalizedPath = string.Equals(path, ":memory:", StringComparison.Ordinal)
            ? path
            : System.IO.Path.GetFullPath(path);
        var effectiveOptions = options ?? new LatticeDatabaseOptions();
        var nativeOptions = effectiveOptions.ToNative();

        // Validate the loaded ABI before passing versioned structs to native code.
        // This also turns missing/mismatched libraries into the documented native
        // boundary exceptions instead of allowing an arbitrary export-compatible
        // library to interpret the options.
        _ = LatticeNative.Version;
        NativeErrorCode error;
        nint nativeHandle;

        // Use OpenV5 when CDC options are specified; otherwise OpenV4 is sufficient.
        var useV5 = effectiveOptions.ChangefeedRetention != 0 || effectiveOptions.SyncMode != 0
            || effectiveOptions.FullFsync != 0 || effectiveOptions.VectorMetric != 0
            || effectiveOptions.VectorM != 0 || effectiveOptions.VectorEfConstruction != 0;

        if (useV5)
        {
            // Probe the CDC bridge before any CDC call, as required by the native
            // contract: "Probe lattice_cdc_info_v1 before any other call."
            _ = LatticeNative.CdcCapabilities;

            var nativeOptionsV5 = effectiveOptions.ToNativeV5();
            try
            {
                error = NativeMethods.OpenV5(normalizedPath, in nativeOptionsV5, out nativeHandle);
            }
            catch (Exception exception) when (
                exception is DllNotFoundException or
                BadImageFormatException or
                EntryPointNotFoundException)
            {
                throw new LatticeNativeLoadException(
                    $"Unable to open LatticeDB {LatticeNative.PinnedVersion}. " +
                    $"{NativeLibraryResolver.DescribeSearch()}.",
                    exception);
            }
        }
        else
        {
            try
            {
                error = NativeMethods.OpenV4(normalizedPath, in nativeOptions, out nativeHandle);
            }
            catch (Exception exception) when (
                exception is DllNotFoundException or
                BadImageFormatException or
                EntryPointNotFoundException)
            {
                throw new LatticeNativeLoadException(
                    $"Unable to open LatticeDB {LatticeNative.PinnedVersion}. " +
                    $"{NativeLibraryResolver.DescribeSearch()}.",
                    exception);
            }
        }

        NativeError.ThrowIfFailed(error, "database/open");
        if (nativeHandle == nint.Zero)
        {
            throw new LatticeException("database/open", NativeErrorCode.Error);
        }

        return new LatticeDatabase(normalizedPath, new SafeLatticeDatabaseHandle(nativeHandle));
    }

    /// <summary>Opens an isolated in-memory database.</summary>
    public static LatticeDatabase OpenMemory(LatticeDatabaseOptions? options = null)
    {
        return Open(":memory:", options);
    }

    /// <summary>Returns every node id currently carrying a label. Unknown labels yield an empty list.</summary>
    public IReadOnlyList<LatticeNodeId> GetNodesByLabel(string label)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        NativeText.Validate(label, nameof(label));
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (closeStarted)
            {
                throw new InvalidOperationException("Database close has started.");
            }

            var error = NativeMethods.GetNodesByLabel(
                handle.DangerousGetHandle(),
                label,
                (nuint)NativeText.GetByteCount(label, nameof(label)),
                out var ids,
                out var count);
            NativeError.ThrowIfFailed(error, "node/list-by-label");
            try
            {
                return NativeCollections.ReadNodeIds(ids, count);
            }
            finally
            {
                if (ids != nint.Zero)
                {
                    NativeMethods.FreeNodeIds(ids, count);
                }
            }
        }
    }

    /// <summary>
    /// Captures the whole database as bytes, folding pending writes first.
    /// Fails while a transaction is open. Write the bytes anywhere; they open
    /// with <see cref="Deserialize(byte[], LatticeDatabaseOptions?)"/>.
    /// </summary>
    public byte[] Serialize()
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (closeStarted)
            {
                throw new InvalidOperationException("Database close has started.");
            }

            var error = NativeMethods.SerializeDatabase(handle.DangerousGetHandle(), out var bytes, out var length);
            NativeError.ThrowIfFailed(error, "database/serialize");
            try
            {
                if (bytes == nint.Zero)
                {
                    throw new LatticeException("database/serialize", NativeErrorCode.Error);
                }

                var count = checked((int)length);
                var buffer = new byte[count];
                Marshal.Copy(bytes, buffer, 0, count);
                return buffer;
            }
            finally
            {
                if (bytes != nint.Zero)
                {
                    NativeMethods.FreeBytes(bytes, length);
                }
            }
        }
    }

    /// <summary>
    /// Opens an independent database from bytes produced by <see cref="Serialize"/>.
    /// The bytes are copied and may be released as soon as this returns.
    /// </summary>
    public static LatticeDatabase Deserialize(byte[] data, LatticeDatabaseOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.Length == 0)
        {
            throw new ArgumentException("Serialized database bytes cannot be empty.", nameof(data));
        }

        var effectiveOptions = options ?? new LatticeDatabaseOptions();
        var nativeOptions = effectiveOptions.ToNative();
        _ = LatticeNative.Version;
        NativeErrorCode error;
        nint nativeHandle;
        unsafe
        {
            fixed (byte* pointer = data)
            {
                try
                {
                    error = NativeMethods.DeserializeDatabase((nint)pointer, (nuint)data.Length, in nativeOptions, out nativeHandle);
                }
                catch (Exception exception) when (
                    exception is DllNotFoundException or
                    BadImageFormatException or
                    EntryPointNotFoundException)
                {
                    throw new LatticeNativeLoadException(
                        $"Unable to open LatticeDB {LatticeNative.PinnedVersion}. " +
                        $"{NativeLibraryResolver.DescribeSearch()}.",
                        exception);
                }
            }
        }
        NativeError.ThrowIfFailed(error, "database/deserialize");
        if (nativeHandle == nint.Zero)
        {
            throw new LatticeException("database/deserialize", NativeErrorCode.Error);
        }

        return new LatticeDatabase("<deserialized>", new SafeLatticeDatabaseHandle(nativeHandle));
    }

    /// <summary>
    /// Creates an equality index for a node label/property pair, scanning
    /// existing matching nodes. Fails while a write transaction is active.
    /// </summary>
    public void CreateNodePropertyIndex(string label, string property)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        ArgumentException.ThrowIfNullOrWhiteSpace(property);
        NativeText.ValidateNullTerminated(label, nameof(label));
        NativeText.ValidateNullTerminated(property, nameof(property));
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (closeStarted)
            {
                throw new InvalidOperationException("Database close has started.");
            }

            var error = NativeMethods.CreateNodePropertyIndex(handle.DangerousGetHandle(), label, property);
            NativeError.ThrowIfFailed(error, "index/create-node-property");
        }
    }

    /// <summary>Drops an equality index for a node label/property pair.</summary>
    public void DropNodePropertyIndex(string label, string property)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        ArgumentException.ThrowIfNullOrWhiteSpace(property);
        NativeText.ValidateNullTerminated(label, nameof(label));
        NativeText.ValidateNullTerminated(property, nameof(property));
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (closeStarted)
            {
                throw new InvalidOperationException("Database close has started.");
            }

            var error = NativeMethods.DropNodePropertyIndex(handle.DangerousGetHandle(), label, property);
            NativeError.ThrowIfFailed(error, "index/drop-node-property");
        }
    }

    /// <summary>
    /// Creates an equality index for an edge type/property pair, scanning
    /// existing matching edges. Fails while a write transaction is active.
    /// </summary>
    public void CreateEdgePropertyIndex(string edgeType, string property)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(edgeType);
        ArgumentException.ThrowIfNullOrWhiteSpace(property);
        NativeText.ValidateNullTerminated(edgeType, nameof(edgeType));
        NativeText.ValidateNullTerminated(property, nameof(property));
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (closeStarted)
            {
                throw new InvalidOperationException("Database close has started.");
            }

            var error = NativeMethods.CreateEdgePropertyIndex(handle.DangerousGetHandle(), edgeType, property);
            NativeError.ThrowIfFailed(error, "index/create-edge-property");
        }
    }

    /// <summary>Drops an equality index for an edge type/property pair.</summary>
    public void DropEdgePropertyIndex(string edgeType, string property)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(edgeType);
        ArgumentException.ThrowIfNullOrWhiteSpace(property);
        NativeText.ValidateNullTerminated(edgeType, nameof(edgeType));
        NativeText.ValidateNullTerminated(property, nameof(property));
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (closeStarted)
            {
                throw new InvalidOperationException("Database close has started.");
            }

            var error = NativeMethods.DropEdgePropertyIndex(handle.DangerousGetHandle(), edgeType, property);
            NativeError.ThrowIfFailed(error, "index/drop-edge-property");
        }
    }

    /// <summary>
    /// Searches vectors across the database, returning up to
    /// <paramref name="count"/> hits ordered by increasing distance.
    /// </summary>
    public IReadOnlyList<LatticeVectorHit> VectorSearch(
        ReadOnlyMemory<float> query, int count, ushort efSearch = 0)
    {
        if (query.Length == 0)
        {
            throw new ArgumentException("A query vector must contain at least one dimension.", nameof(query));
        }

        if (count < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(count), "The result count must be positive.");
        }

        var values = query.ToArray();
        var pinned = GCHandle.Alloc(values, GCHandleType.Pinned);
        try
        {
            lock (gate)
            {
                ObjectDisposedException.ThrowIf(closed, this);
                if (closeStarted)
                {
                    throw new InvalidOperationException("Database close has started.");
                }

                var error = NativeMethods.VectorSearch(
                    handle.DangerousGetHandle(),
                    pinned.AddrOfPinnedObject(),
                    checked((uint)values.Length),
                    checked((uint)count),
                    efSearch,
                    out var result);
                NativeError.ThrowIfFailed(error, "vector/search");
                try
                {
                    return NativeCollections.ReadVectorHits(result);
                }
                finally
                {
                    NativeMethods.FreeVectorResult(result);
                }
            }
        }
        finally
        {
            pinned.Free();
        }
    }

    /// <summary>Creates a full-text index over one node label/property pair of string properties.</summary>
    public void CreateNodeFtsIndex(string label, string property)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        ArgumentException.ThrowIfNullOrWhiteSpace(property);
        NativeText.ValidateNullTerminated(label, nameof(label));
        NativeText.ValidateNullTerminated(property, nameof(property));
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (closeStarted)
            {
                throw new InvalidOperationException("Database close has started.");
            }

            var error = NativeMethods.CreateNodeFtsIndex(handle.DangerousGetHandle(), label, property);
            NativeError.ThrowIfFailed(error, "index/create-node-fts");
        }
    }

    /// <summary>Drops a full-text index over one node label/property pair.</summary>
    public void DropNodeFtsIndex(string label, string property)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        ArgumentException.ThrowIfNullOrWhiteSpace(property);
        NativeText.ValidateNullTerminated(label, nameof(label));
        NativeText.ValidateNullTerminated(property, nameof(property));
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (closeStarted)
            {
                throw new InvalidOperationException("Database close has started.");
            }

            var error = NativeMethods.DropNodeFtsIndex(handle.DangerousGetHandle(), label, property);
            NativeError.ThrowIfFailed(error, "index/drop-node-fts");
        }
    }

    /// <summary>Gets whether a node full-text index exists.</summary>
    public bool NodeFtsIndexExists(string label, string property)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        ArgumentException.ThrowIfNullOrWhiteSpace(property);
        NativeText.ValidateNullTerminated(label, nameof(label));
        NativeText.ValidateNullTerminated(property, nameof(property));
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (closeStarted)
            {
                throw new InvalidOperationException("Database close has started.");
            }

            var error = NativeMethods.NodeFtsIndexExists(handle.DangerousGetHandle(), label, property, out var exists);
            NativeError.ThrowIfFailed(error, "index/check-node-fts");
            return exists != 0;
        }
    }

    /// <summary>Creates a full-text index over one edge type/property pair of string properties.</summary>
    public void CreateEdgeFtsIndex(string edgeType, string property)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(edgeType);
        ArgumentException.ThrowIfNullOrWhiteSpace(property);
        NativeText.ValidateNullTerminated(edgeType, nameof(edgeType));
        NativeText.ValidateNullTerminated(property, nameof(property));
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (closeStarted)
            {
                throw new InvalidOperationException("Database close has started.");
            }

            var error = NativeMethods.CreateEdgeFtsIndex(handle.DangerousGetHandle(), edgeType, property);
            NativeError.ThrowIfFailed(error, "index/create-edge-fts");
        }
    }

    /// <summary>Drops a full-text index over one edge type/property pair.</summary>
    public void DropEdgeFtsIndex(string edgeType, string property)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(edgeType);
        ArgumentException.ThrowIfNullOrWhiteSpace(property);
        NativeText.ValidateNullTerminated(edgeType, nameof(edgeType));
        NativeText.ValidateNullTerminated(property, nameof(property));
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (closeStarted)
            {
                throw new InvalidOperationException("Database close has started.");
            }

            var error = NativeMethods.DropEdgeFtsIndex(handle.DangerousGetHandle(), edgeType, property);
            NativeError.ThrowIfFailed(error, "index/drop-edge-fts");
        }
    }

    /// <summary>Gets whether an edge full-text index exists.</summary>
    public bool EdgeFtsIndexExists(string edgeType, string property)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(edgeType);
        ArgumentException.ThrowIfNullOrWhiteSpace(property);
        NativeText.ValidateNullTerminated(edgeType, nameof(edgeType));
        NativeText.ValidateNullTerminated(property, nameof(property));
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (closeStarted)
            {
                throw new InvalidOperationException("Database close has started.");
            }

            var error = NativeMethods.EdgeFtsIndexExists(handle.DangerousGetHandle(), edgeType, property, out var exists);
            NativeError.ThrowIfFailed(error, "index/check-edge-fts");
            return exists != 0;
        }
    }

    /// <summary>
    /// Searches one declared node index with BM25 scoring. Searching without a
    /// declared index fails instead of returning no rows.
    /// <paramref name="limit"/> must be positive.
    /// </summary>
    public IReadOnlyList<LatticeFtsHit> FtsSearch(string label, string property, string query, int limit)
    {
        ValidateFtsArguments(label, property, query, limit);
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (closeStarted)
            {
                throw new InvalidOperationException("Database close has started.");
            }

            var error = NativeMethods.FtsSearch(
                handle.DangerousGetHandle(),
                label,
                property,
                query,
                (nuint)NativeText.GetByteCount(query, nameof(query)),
                checked((uint)limit),
                out var result);
            NativeError.ThrowIfFailed(error, "fts/search");
            try
            {
                return NativeCollections.ReadFtsHits(result);
            }
            finally
            {
                NativeMethods.FreeFtsResult(result);
            }
        }
    }

    /// <summary>
    /// Searches one declared node index with typo tolerance. Zero
    /// <paramref name="maxDistance"/> and <paramref name="minTermLength"/>
    /// select engine defaults. <paramref name="limit"/> must be positive.
    /// </summary>
    public IReadOnlyList<LatticeFtsHit> FtsSearchFuzzy(
        string label, string property, string query, int limit, int maxDistance = 0, int minTermLength = 0)
    {
        ValidateFtsArguments(label, property, query, limit);
        if (maxDistance < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxDistance));
        }

        if (minTermLength < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(minTermLength));
        }

        lock (gate)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (closeStarted)
            {
                throw new InvalidOperationException("Database close has started.");
            }

            var error = NativeMethods.FtsSearchFuzzy(
                handle.DangerousGetHandle(),
                label,
                property,
                query,
                (nuint)NativeText.GetByteCount(query, nameof(query)),
                checked((uint)limit),
                checked((uint)maxDistance),
                checked((uint)minTermLength),
                out var result);
            NativeError.ThrowIfFailed(error, "fts/search-fuzzy");
            try
            {
                return NativeCollections.ReadFtsHits(result);
            }
            finally
            {
                NativeMethods.FreeFtsResult(result);
            }
        }
    }

    private static void ValidateFtsArguments(string label, string property, string query, int limit)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        ArgumentException.ThrowIfNullOrWhiteSpace(property);
        ArgumentException.ThrowIfNullOrWhiteSpace(query);
        NativeText.ValidateNullTerminated(label, nameof(label));
        NativeText.ValidateNullTerminated(property, nameof(property));
        NativeText.Validate(query, nameof(query));
        if (limit <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(limit), "The result limit must be positive.");
        }
    }

    /// <summary>Begins an explicit read-only transaction.</summary>
    public LatticeTransaction BeginReadTransaction()
    {
        return BeginTransaction(LatticeTransactionMode.ReadOnly);
    }

    /// <summary>Begins an explicit read-write transaction.</summary>
    public LatticeTransaction BeginWriteTransaction()
    {
        return BeginTransaction(LatticeTransactionMode.ReadWrite);
    }

    /// <summary>Runs a read-only transaction and commits it when the callback succeeds.</summary>
    public void ExecuteRead(Action<LatticeTransaction> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        ExecuteTransaction(LatticeTransactionMode.ReadOnly, transaction =>
        {
            action(transaction);
            return 0;
        });
    }

    /// <summary>Runs a read-only transaction and returns the callback's detached result.</summary>
    public TResult ExecuteRead<TResult>(Func<LatticeTransaction, TResult> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        return ExecuteTransaction(LatticeTransactionMode.ReadOnly, action);
    }

    /// <summary>Runs a read-write transaction and commits it when the callback succeeds.</summary>
    public void ExecuteWrite(Action<LatticeTransaction> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        ExecuteTransaction(LatticeTransactionMode.ReadWrite, transaction =>
        {
            action(transaction);
            return 0;
        });
    }

    /// <summary>Runs a read-write transaction and returns the callback's detached result.</summary>
    public TResult ExecuteWrite<TResult>(Func<LatticeTransaction, TResult> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        return ExecuteTransaction(LatticeTransactionMode.ReadWrite, action);
    }

    /// <summary>Prepares a parameterized Cypher query for this database.</summary>
    public LatticeQuery Prepare(string cypher)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cypher);
        NativeText.ValidateNullTerminated(cypher, nameof(cypher));

        lock (gate)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (closeStarted)
            {
                throw new InvalidOperationException("Database close has started.");
            }

            var error = NativeMethods.PrepareQuery(handle.DangerousGetHandle(), cypher, out var nativeQuery);
            NativeError.ThrowIfFailed(error, "query/prepare");
            if (nativeQuery == nint.Zero)
            {
                throw new LatticeException("query/prepare", NativeErrorCode.Error);
            }

            SafeLatticeQueryHandle queryHandle;
            try
            {
                queryHandle = new SafeLatticeQueryHandle(nativeQuery, handle, ReleaseQueryFromFinalizer);
            }
            catch
            {
                NativeMethods.FreeQuery(nativeQuery);
                throw;
            }

            activeQueries++;
            try
            {
                return new LatticeQuery(this, queryHandle);
            }
            catch
            {
                queryHandle.Dispose();
                throw;
            }
        }
    }

    /// <summary>Closes the database after all child resources have completed.</summary>
    public void Close()
    {
        lock (gate)
        {
            if (closed)
            {
                return;
            }

            if (closeStarted)
            {
                throw new InvalidOperationException("Database close is already in progress.");
            }

            if (activeTransactions != 0 || activeQueries != 0 || activeCdcLeases != 0)
            {
                var details = new List<string>();
                if (activeTransactions != 0)
                {
                    details.Add($"{activeTransactions} transaction(s)");
                }

                if (activeQueries != 0)
                {
                    details.Add(activeQueries == 1
                        ? "1 prepared query"
                        : $"{activeQueries} prepared queries");
                }

                if (activeCdcLeases != 0)
                {
                    details.Add(activeCdcLeases == 1
                        ? "1 CDC operation"
                        : $"{activeCdcLeases} CDC operations");
                }

                throw new InvalidOperationException(
                    $"Database cannot close while {string.Join(" and ", details)} remain active.");
            }

            closeStarted = true;
            var error = handle.CloseChecked();
            if (error == NativeErrorCode.InvalidArgument)
            {
                closeStarted = false;
                NativeError.ThrowIfFailed(error, "database/close");
            }

            closed = true;
            handle.Dispose();
            NativeError.ThrowIfFailed(error, "database/close");
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Close();
    }

    internal void ReleaseChild()
    {
        lock (gate)
        {
            if (activeTransactions <= 0)
            {
                throw new InvalidOperationException("Database child ownership is unbalanced.");
            }

            activeTransactions--;
        }
    }

    internal void ReleaseQueryChild()
    {
        lock (gate)
        {
            if (activeQueries <= 0)
            {
                throw new InvalidOperationException("Database query ownership is unbalanced.");
            }

            activeQueries--;
        }
    }

    /// <summary>Acquires a CDC child lease, pinning the database for the duration
    /// of a CDC operation. The caller must dispose the returned handle to
    /// release the lease.</summary>
    internal SafeCdcLeaseHandle AcquireCdcLease()
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (closeStarted)
            {
                throw new InvalidOperationException("Database close has started.");
            }

            var nativeHandle = handle.DangerousGetHandle();
            var lease = new SafeCdcLeaseHandle(nativeHandle, handle, ReleaseCdcChild);
            activeCdcLeases++;
            return lease;
        }
    }

    internal void ReleaseCdcChild()
    {
        lock (gate)
        {
            if (activeCdcLeases <= 0)
            {
                throw new InvalidOperationException("CDC lease ownership is unbalanced.");
            }

            activeCdcLeases--;
        }
    }

    /// <summary>Gets the CDC capability bits reported by the native library.</summary>
    internal ulong GetCdcCapabilities()
    {
        using var lease = AcquireCdcLease();
        ulong bits;
        var buildId = new byte[32];
        var code = NativeMethods.CdcInfo(out bits, buildId);
        NativeCdcErrorMap.ThrowIfFailed(code, "cdc/info");
        return bits;
    }

    /// <summary>Enrolls this database for CDC with the given history identity.</summary>
    internal int CdcEnroll(byte[] history)
    {
        using var lease = AcquireCdcLease();
        return NativeMethods.CdcEnroll(handle.DangerousGetHandle(), history);
    }

    /// <summary>Gets the CDC status for this database.</summary>
    internal int CdcStatus(byte[] status)
    {
        using var lease = AcquireCdcLease();
        return NativeMethods.CdcStatus(handle.DangerousGetHandle(), status);
    }

    /// <summary>Gets the CDC anchor at or before the given sequence.</summary>
    internal int CdcAnchor(ulong atOrBefore, byte[] anchor)
    {
        using var lease = AcquireCdcLease();
        return NativeMethods.CdcAnchor(handle.DangerousGetHandle(), atOrBefore, anchor);
    }

    /// <summary>Audits the CDC anchor chain.</summary>
    internal int CdcAudit()
    {
        using var lease = AcquireCdcLease();
        return NativeMethods.CdcAudit(handle.DangerousGetHandle());
    }

    /// <summary>Verifies a CDC token.</summary>
    internal int CdcVerify(byte[] token)
    {
        using var lease = AcquireCdcLease();
        return NativeMethods.CdcVerify(handle.DangerousGetHandle(), token);
    }

    /// <summary>Reads CDC events.</summary>
    internal int CdcRead(byte[] token, ulong maxEvents, byte[] dst, ulong capacity, out ulong used)
    {
        using var lease = AcquireCdcLease();
        return NativeMethods.CdcRead(handle.DangerousGetHandle(), token, maxEvents, dst, capacity, out used);
    }

    /// <summary>Trims the CDC change feed.</summary>
    internal int CdcTrim(out ulong removed)
    {
        using var lease = AcquireCdcLease();
        return NativeMethods.CdcTrim(handle.DangerousGetHandle(), out removed);
    }

    #region Public CDC API (S03)

    /// <summary>
    /// Enrolls this database for CDC (change data capture) with the given history identity.
    /// The history is a caller-chosen 16-byte identity that anchors all future CDC tokens.
    /// </summary>
    /// <remarks>
    /// Enrollment requires a file-backed database under the pinned native revision: the enrollment
    /// identity and anchors are persisted in the database write-ahead log. Enrolling an in-memory
    /// database is unsupported and is rejected by the native bridge; under the current native
    /// revision this surfaces as <see cref="LatticeCdcError.Protocol"/> (native code -16), which is
    /// subject to upstream reconciliation. In-memory databases remain supported for all other
    /// operations. Create a new file-backed database with <c>Create = true</c>; reopen an existing
    /// one without <c>Create</c> so it is never silently recreated.
    /// </remarks>
    /// <param name="history">The 16-byte history identity.</param>
    /// <exception cref="LatticeCdcException">Enrollment failed (e.g. already enrolled, gap detected).</exception>
    /// <exception cref="InvalidOperationException">The database is closed or closing.</exception>
    public void EnrollCdc(Guid history)
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (closeStarted)
                throw new InvalidOperationException("Database close has started.");
        }

        var historyBytes = history.ToByteArray();
        // Probe the CDC bridge before enrolling, as required by the native contract:
        // "Probe lattice_cdc_info_v1 before any other call."
        _ = LatticeNative.CdcCapabilities;
        var code = CdcEnroll(historyBytes);
        if (code != 0)
            NativeCdcErrorMap.ThrowIfFailed(code, "cdc/enroll");
    }

    /// <summary>
    /// Enrolls this database for CDC with a new random history identity.
    /// </summary>
    /// <returns>The assigned <see cref="Guid"/> history identity.</returns>
    public Guid EnrollCdc()
    {
        var history = Guid.NewGuid();
        EnrollCdc(history);
        return history;
    }

    /// <summary>
    /// Gets the CDC status for this database, reporting enrollment state,
    /// retention policy, sequence bounds, and the history identity.
    /// </summary>
    /// <returns>A <see cref="LatticeCdcStatus"/> record.</returns>
    /// <exception cref="LatticeCdcException">The status call failed.</exception>
    /// <exception cref="InvalidOperationException">The database is closed or closing.</exception>
    public LatticeCdcStatus GetCdcStatus()
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (closeStarted)
                throw new InvalidOperationException("Database close has started.");
        }

        var statusBytes = new byte[56];
        var code = CdcStatus(statusBytes);
        if (code != 0)
            NativeCdcErrorMap.ThrowIfFailed(code, "cdc/status");
        return LatticeCdcStatus.FromBytes(statusBytes);
    }

    /// <summary>
    /// Gets the greatest CDC anchor at or before the specified sequence number,
    /// or the latest anchor when <see cref="ulong.MaxValue"/> is supplied.
    /// </summary>
    /// <param name="atOrBefore">The maximum sequence to search, or <see cref="ulong.MaxValue"/> for the latest.</param>
    /// <returns>The matching <see cref="LatticeCdcAnchor"/>.</returns>
    /// <exception cref="LatticeCdcException">No anchor was found (LatticeCdcError.None) or the position is below the retained floor (LatticeCdcError.Gap).</exception>
    /// <exception cref="InvalidOperationException">The database is closed or closing.</exception>
    public LatticeCdcAnchor GetCdcAnchor(ulong atOrBefore = ulong.MaxValue)
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (closeStarted)
                throw new InvalidOperationException("Database close has started.");
        }

        var anchorBytes = new byte[89];
        var code = CdcAnchor(atOrBefore, anchorBytes);
        if (code == 2) // NONE
            throw new LatticeCdcException(LatticeCdcError.None, "cdc/anchor", code, "No anchor found at or before the specified position.");
        if (code == -5) // GAP
            throw new LatticeCdcException(LatticeCdcError.Gap, "cdc/anchor", code, "The requested position is below the retained floor.");
        if (code != 0)
            NativeCdcErrorMap.ThrowIfFailed(code, "cdc/anchor");
        return LatticeCdcAnchor.FromBytes(anchorBytes);
    }

    /// <summary>
    /// Audits the retained CDC anchor chain: coverage, predecessor links, event
    /// recomputation, genesis, and any unanchored prefix. Throws on the first
    /// inconsistency found.
    /// </summary>
    /// <exception cref="LatticeCdcException">The audit detected a gap or corruption.</exception>
    /// <exception cref="InvalidOperationException">The database is closed or closing.</exception>
    public void AuditCdc()
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (closeStarted)
                throw new InvalidOperationException("Database close has started.");
        }

        var code = CdcAudit();
        if (code != 0)
            NativeCdcErrorMap.ThrowIfFailed(code, "cdc/audit");
    }

    /// <summary>
    /// Verifies a CDC token against this database's history without reading events.
    /// Verifies identity, enrollment, retention, and anchor consistency.
    /// </summary>
    /// <param name="token">The token to verify.</param>
    /// <exception cref="LatticeCdcException">Verification failed (mismatch, history, position, etc.).</exception>
    /// <exception cref="ArgumentNullException">The token is null.</exception>
    /// <exception cref="InvalidOperationException">The database is closed or closing.</exception>
    public void VerifyCdcToken(LatticeCdcToken token)
    {
        ArgumentNullException.ThrowIfNull(token);
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (closeStarted)
                throw new InvalidOperationException("Database close has started.");
        }

        var code = CdcVerify(token.ToRawBytes());
        if (code != 0)
            NativeCdcErrorMap.ThrowIfFailed(code, "cdc/verify");
    }

    /// <summary>
    /// Reads one complete committed transaction after the verified boundary.
    /// Returns the raw event bytes and the anchor that precedes them.
    /// </summary>
    /// <param name="token">The verified read boundary token.</param>
    /// <param name="maxEvents">Maximum events per transaction (1..65536).</param>
    /// <returns>
    /// A tuple of the preceding anchor bytes (89) and event bytes.
    /// Returns <c>null</c> for the anchor and empty events when the tail is reached (EMPTY).
    /// </returns>
    /// <exception cref="LatticeCdcException">Read failed (gap, size, mismatch, etc.).</exception>
    /// <exception cref="ArgumentNullException">The token is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">maxEvents is outside 1..65536.</exception>
    /// <exception cref="InvalidOperationException">The database is closed or closing.</exception>
    public (LatticeCdcAnchor? Anchor, byte[] Events) ReadCdc(LatticeCdcToken token, ulong maxEvents = 4096)
    {
        ArgumentNullException.ThrowIfNull(token);
        if (maxEvents is < 1 or > 65536)
            throw new ArgumentOutOfRangeException(nameof(maxEvents), maxEvents, "maxEvents must be 1..65536.");

        lock (gate)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (closeStarted)
                throw new InvalidOperationException("Database close has started.");
        }

        // Start with a reasonable buffer; grow if the native code reports SIZE.
        var capacity = 4096UL;
        var dst = new byte[capacity];
        var rawToken = token.ToRawBytes();

        while (true)
        {
            var code = CdcRead(rawToken, maxEvents, dst, capacity, out var used);
            if (code == 0) // OK — transaction read
            {
                var anchorBytes = new byte[89];
                Array.Copy(dst, 0, anchorBytes, 0, 89);
                var anchor = LatticeCdcAnchor.FromBytes(anchorBytes);
                var eventLength = (int)(used - 89);
                var events = new byte[eventLength];
                Array.Copy(dst, 89, events, 0, eventLength);
                return (anchor, events);
            }
            if (code == 1) // EMPTY — validated tail
            {
                return (null, Array.Empty<byte>());
            }
            if (code == -7 && capacity < 67108864) // SIZE — buffer too small, grow
            {
                capacity = Math.Min(capacity * 4, 67108864UL);
                dst = new byte[capacity];
                continue;
            }
            NativeCdcErrorMap.ThrowIfFailed(code, "cdc/read");
            throw new LatticeCdcException(LatticeCdcError.Protocol, "cdc/read", code);
        }
    }

    /// <summary>
    /// Applies the registered CDC retention policy in full now.
    /// </summary>
    /// <returns>The number of events removed.</returns>
    /// <exception cref="LatticeCdcException">Trim failed (e.g. write transaction is open).</exception>
    /// <exception cref="InvalidOperationException">The database is closed or closing.</exception>
    public ulong TrimCdc()
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (closeStarted)
                throw new InvalidOperationException("Database close has started.");
        }

        var code = CdcTrim(out var removed);
        if (code != 0)
            NativeCdcErrorMap.ThrowIfFailed(code, "cdc/trim");
        return removed;
    }

    /// <summary>
    /// Creates a CDC origin token for the given history. This is the starting
    /// position for reading all committed changes from the beginning.
    /// </summary>
    /// <param name="history">The 16-byte history identity (must match the enrolled history).</param>
    /// <returns>A <see cref="LatticeCdcToken"/> at the origin position.</returns>
    public static LatticeCdcToken CreateCdcOriginToken(Guid history) => LatticeCdcToken.Origin(history);

    /// <summary>
    /// Creates a CDC anchor token from a previously retrieved anchor.
    /// </summary>
    /// <param name="history">The 16-byte history identity.</param>
    /// <param name="anchor">The anchor to build the token from.</param>
    /// <returns>A <see cref="LatticeCdcToken"/> at the anchor position.</returns>
    public static LatticeCdcToken CreateCdcAnchorToken(Guid history, LatticeCdcAnchor anchor) =>
        LatticeCdcToken.FromAnchor(history, anchor);

    #endregion

    private LatticeTransaction BeginTransaction(LatticeTransactionMode mode)
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (closeStarted)
            {
                throw new InvalidOperationException("Database close has started.");
            }

            var nativeMode = mode == LatticeTransactionMode.ReadOnly
                ? NativeTransactionMode.ReadOnly
                : NativeTransactionMode.ReadWrite;
            var error = NativeMethods.Begin(handle.DangerousGetHandle(), nativeMode, out var nativeTransaction);
            NativeError.ThrowIfFailed(error, "transaction/begin");
            if (nativeTransaction == nint.Zero)
            {
                throw new LatticeException("transaction/begin", NativeErrorCode.Error);
            }

            SafeLatticeTransactionHandle transactionHandle;
            try
            {
                transactionHandle = new SafeLatticeTransactionHandle(
                    nativeTransaction,
                    handle,
                    ReleaseChildFromFinalizer);
            }
            catch
            {
                // The native transaction was created, but its managed owner
                // could not be constructed. Release it immediately rather
                // than waiting for a SafeHandle that was never published.
                _ = NativeMethods.Rollback(nativeTransaction);
                throw;
            }

            activeTransactions++;
            try
            {
                return new LatticeTransaction(this, transactionHandle, mode);
            }
            catch
            {
                // Dispose while the child count is registered so the handle's
                // owner-release callback balances the count on construction
                // failure as well.
                transactionHandle.Dispose();
                throw;
            }
        }
    }

    private TResult ExecuteTransaction<TResult>(
        LatticeTransactionMode mode,
        Func<LatticeTransaction, TResult> action)
    {
        var transaction = BeginTransaction(mode);
        try
        {
            try
            {
                var result = action(transaction);
                if (result is LatticeQueryResult queryResult)
                {
                    queryResult.Dispose();
                    throw new InvalidOperationException(
                        "A scoped transaction callback must return detached data; " +
                        "materialize query results with LatticeQuery.ExecuteAll first.");
                }

                if (result is LatticeTransaction)
                {
                    throw new InvalidOperationException(
                        "A scoped transaction callback cannot return its transaction owner.");
                }

                transaction.Commit();
                return result;
            }
            catch (Exception primaryException)
            {
                if (transaction.IsCompleted)
                {
                    throw;
                }

                try
                {
                    transaction.Rollback();
                }
                catch (Exception rollbackException)
                {
                    throw new AggregateException(
                        "The transaction operation failed and rollback also failed.",
                        primaryException,
                        rollbackException);
                }

                throw;
            }
        }
        finally
        {
            transaction.Dispose();
        }
    }

    private void ReleaseChildFromFinalizer()
    {
        lock (gate)
        {
            if (activeTransactions > 0)
            {
                activeTransactions--;
            }
        }
    }

    private void ReleaseQueryFromFinalizer()
    {
        lock (gate)
        {
            if (activeQueries > 0)
            {
                activeQueries--;
            }
        }
    }
}
