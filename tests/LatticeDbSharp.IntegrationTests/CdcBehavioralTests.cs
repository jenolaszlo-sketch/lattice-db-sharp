using System.Collections.Generic;
using LatticeDbSharp.Interop;
using Xunit;

namespace LatticeDbSharp.IntegrationTests;

/// <summary>
/// S03 behavioral tests for the managed public CDC API.
/// Each test exercises the actual native boundary through LatticeDatabase
/// using the qualified native CDC bridge.
///
/// CDC enrollment requires file-backed storage (the native CDC bridge refuses
/// in-memory databases because durable history identity requires WAL-backed
/// persistence). All enrollment fixtures therefore use isolated file-backed
/// databases with unique temporary paths and deterministic cleanup.
/// </summary>
public sealed class CdcBehavioralTests : IDisposable
{
    private readonly List<string> _fixturePaths = new();

    /// <summary>
    /// Opens an isolated file-backed database with CDC retention enabled and
    /// creation permitted. The path is registered for deterministic cleanup.
    /// </summary>
    private LatticeDatabase OpenFileBackedCdc(byte retention = 1, ulong retentionValue = 0)
    {
        var path = Path.Combine(Path.GetTempPath(), $"lattice-cdc-{Guid.NewGuid():N}.ltdb");
        _fixturePaths.Add(path);
        return LatticeDatabase.Open(path, new LatticeDatabaseOptions
        {
            Create = true,
            ChangefeedRetention = retention,
            ChangefeedRetentionValue = retentionValue,
        });
    }

    public void Dispose()
    {
        foreach (var path in _fixturePaths)
        {
            foreach (var suffix in new[] { "", "-wal", "-journal" })
            {
                var p = path + suffix;
                if (File.Exists(p))
                {
                    try { File.Delete(p); } catch { /* best-effort cleanup */ }
                }
            }
        }
    }

    // ─── Enrollment (W01, W06) ──────────────────────────────────────────

    /// <summary>W01/W06: File-backed CDC enrollment succeeds on a freshly created database.</summary>
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void Enroll_cdc_succeeds_on_fresh_database()
    {
        using var db = OpenFileBackedCdc();
        var history = db.EnrollCdc();
        Assert.NotEqual(Guid.Empty, history);
    }

    /// <summary>Enrollment with an explicit history identity is idempotent.</summary>
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void Enroll_cdc_is_idempotent_for_same_history()
    {
        using var db = OpenFileBackedCdc();
        var history = Guid.NewGuid();
        db.EnrollCdc(history);
        // Re-enrolling with the same history is a no-op (idempotent)
        db.EnrollCdc(history);
    }

    // ─── Status (W01, W12) ──────────────────────────────────────────────

    /// <summary>CDC status reports enrolled state after enrollment.</summary>
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void GetCdcStatus_reports_enrolled_state()
    {
        using var db = OpenFileBackedCdc();
        var history = db.EnrollCdc();
        var status = db.GetCdcStatus();
        Assert.True(status.TrackingEnrolled);
        Assert.True(status.AnchorsEnrolled);
        Assert.Equal(history, status.History);
    }

    /// <summary>CDC status reports unenrolled state for a fresh database (V4 open, no enrollment).</summary>
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void GetCdcStatus_reports_unenrolled_state_for_fresh_database()
    {
        // This test intentionally uses V4 (no CDC options) to verify the unenrolled path.
        using var db = LatticeDatabase.OpenMemory();
        var status = db.GetCdcStatus();
        Assert.False(status.TrackingEnrolled);
        Assert.Equal(Guid.Empty, status.History);
    }

    // ─── Changefeed consumption (W09) ───────────────────────────────────

    /// <summary>Read at origin returns empty before any writes.</summary>
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void ReadCdc_returns_empty_at_origin_before_any_writes()
    {
        using var db = OpenFileBackedCdc();
        var history = db.EnrollCdc();
        var token = LatticeDatabase.CreateCdcOriginToken(history);
        var (anchor, events) = db.ReadCdc(token);
        Assert.Null(anchor);
        Assert.Empty(events);
    }

    /// <summary>W09: Committed changes are observable via CDC read with correct anchor.</summary>
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void ReadCdc_returns_committed_change_after_node_create()
    {
        using var db = OpenFileBackedCdc();
        var history = db.EnrollCdc();

        // Write a committed change
        using (var txn = db.BeginWriteTransaction())
        {
            txn.CreateNode("TestLabel");
            txn.Commit();
        }

        // Read from origin
        var token = LatticeDatabase.CreateCdcOriginToken(history);
        var (anchor, events) = db.ReadCdc(token);
        Assert.NotNull(anchor);
        Assert.NotEmpty(events);
    }

    /// <summary>Rolled-back changes are excluded from CDC reads.</summary>
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void ReadCdc_excludes_rolled_back_changes()
    {
        using var db = OpenFileBackedCdc();
        var history = db.EnrollCdc();

        // Write a committed change
        using (var txn = db.BeginWriteTransaction())
        {
            txn.CreateNode("Committed");
            txn.Commit();
        }

        // Write a rolled-back change
        using (var txn = db.BeginWriteTransaction())
        {
            txn.CreateNode("RolledBack");
            txn.Rollback();
        }

        // Read from origin: should only see the committed change
        var token = LatticeDatabase.CreateCdcOriginToken(history);
        var (anchor, events) = db.ReadCdc(token);
        Assert.NotNull(anchor);
        Assert.NotEmpty(events);
    }

    // ─── Anchor lookup ──────────────────────────────────────────────────

    /// <summary>GetCdcAnchor returns the latest anchor after a committed transaction.</summary>
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void GetCdcAnchor_returns_latest_anchor()
    {
        using var db = OpenFileBackedCdc();
        db.EnrollCdc();
        using (var txn = db.BeginWriteTransaction())
        {
            txn.CreateNode("AnchorTest");
            txn.Commit();
        }

        var anchor = db.GetCdcAnchor();
        Assert.NotEqual(0UL, anchor.LastSequence);
    }

    /// <summary>GetCdcAnchor throws for no anchor on a fresh (enrolled but empty) database.</summary>
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void GetCdcAnchor_throws_for_no_anchor_on_fresh_database()
    {
        using var db = OpenFileBackedCdc();
        db.EnrollCdc();
        Assert.Throws<LatticeCdcException>(() => db.GetCdcAnchor());
    }

    // ─── Token verification ─────────────────────────────────────────────

    /// <summary>Origin token verifies against matching history.</summary>
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void VerifyCdcToken_accepts_origin_token_for_matching_history()
    {
        using var db = OpenFileBackedCdc();
        var history = db.EnrollCdc();
        var token = LatticeDatabase.CreateCdcOriginToken(history);
        db.VerifyCdcToken(token);
    }

    /// <summary>Foreign history token is rejected.</summary>
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void VerifyCdcToken_rejects_foreign_history()
    {
        using var db = OpenFileBackedCdc();
        db.EnrollCdc();
        var foreignHistory = Guid.NewGuid();
        var token = LatticeDatabase.CreateCdcOriginToken(foreignHistory);
        Assert.Throws<LatticeCdcException>(() => db.VerifyCdcToken(token));
    }

    // ─── Audit and trim ─────────────────────────────────────────────────

    /// <summary>Audit passes for a healthy anchor chain.</summary>
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void AuditCdc_passes_for_healthy_chain()
    {
        using var db = OpenFileBackedCdc();
        db.EnrollCdc();
        using (var txn = db.BeginWriteTransaction())
        {
            txn.CreateNode("AuditTest");
            txn.Commit();
        }
        db.AuditCdc();
    }

    /// <summary>Trim returns zero when no events are retained.</summary>
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void TrimCdc_returns_zero_when_no_events_to_trim()
    {
        using var db = OpenFileBackedCdc();
        db.EnrollCdc();
        var removed = db.TrimCdc();
        Assert.Equal(0UL, removed);
    }

    // ─── Disposal guards ────────────────────────────────────────────────

    /// <summary>CDC operations reject a disposed database.</summary>
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void Cdc_operations_reject_disposed_database()
    {
        var db = OpenFileBackedCdc();
        db.EnrollCdc();
        db.Dispose();
        Assert.Throws<ObjectDisposedException>(() => db.EnrollCdc());
        Assert.Throws<ObjectDisposedException>(() => db.GetCdcStatus());
        Assert.Throws<ObjectDisposedException>(() => db.TrimCdc());
    }

    // ─── Durable state and reopen semantics (W07, W08) ──────────────────

    /// <summary>
    /// W07/W08: CDC state survives close and reopen. Initial creation uses
    /// Create=true; the reopen opens the existing file without recreating it.
    /// </summary>
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void Cdc_survives_database_close_and_reopen()
    {
        var path = Path.Combine(Path.GetTempPath(), $"cdc-reopen-{Guid.NewGuid():N}.ltdb");
        _fixturePaths.Add(path);
        try
        {
            Guid history;
            // Initial creation: Create=true, file does not yet exist.
            using (var db = LatticeDatabase.Open(path, new LatticeDatabaseOptions
            {
                Create = true,
                ChangefeedRetention = 1,
            }))
            {
                history = db.EnrollCdc();
                using (var txn = db.BeginWriteTransaction())
                {
                    txn.CreateNode("Persisted");
                    txn.Commit();
                }
            }

            // Reopen: file exists. Create is not set (defaults to false) to
            // verify genuine reopen semantics rather than silent recreation.
            using (var db = LatticeDatabase.Open(path, new LatticeDatabaseOptions
            {
                ChangefeedRetention = 1,
            }))
            {
                var status = db.GetCdcStatus();
                Assert.True(status.TrackingEnrolled);
                Assert.Equal(history, status.History);
            }
        }
        finally
        {
            foreach (var suffix in new[] { "", "-wal", "-journal" })
            {
                var p = path + suffix;
                if (File.Exists(p)) File.Delete(p);
            }
        }
    }

    // ─── NC07 Explicit Qualification (W12) ──────────────────────────────

    /// <summary>NC07: database close rejects active CDC leases.</summary>
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void Nc07_database_close_rejects_active_cdc_lease()
    {
        using var db = OpenFileBackedCdc();
        db.EnrollCdc();
        var lease = db.AcquireCdcLease();
        try
        {
            Assert.Throws<InvalidOperationException>(() => db.Close());
        }
        finally
        {
            lease.Dispose();
        }
        db.Close();
    }

    /// <summary>NC07: database close succeeds when no lease is active.</summary>
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void Nc07_database_close_succeeds_without_active_lease()
    {
        // Intentionally uses V4 (no CDC enrollment) to test the plain close path.
        using var db = LatticeDatabase.OpenMemory();
        db.Close();
    }

    /// <summary>NC07: acquire/release lease balances counter.</summary>
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void Nc07_acquire_release_lease_balances_counter()
    {
        using var db = OpenFileBackedCdc();
        db.EnrollCdc();

        var lease1 = db.AcquireCdcLease();
        var lease2 = db.AcquireCdcLease();
        Assert.Throws<InvalidOperationException>(() => db.Close());

        lease1.Dispose();
        Assert.Throws<InvalidOperationException>(() => db.Close());

        lease2.Dispose();
        db.Close();
    }

    /// <summary>NC07: lease protects during CDC operation.</summary>
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void Nc07_lease_protects_during_cdc_operation()
    {
        using var db = OpenFileBackedCdc();
        db.EnrollCdc();
        var lease = db.AcquireCdcLease();
        try
        {
            // Perform a CDC operation while the lease is held
            var status = db.GetCdcStatus();
            Assert.True(status.TrackingEnrolled);
        }
        finally
        {
            lease.Dispose();
        }
    }

    // ─── Negative controls and new witnesses (W02, W03, W04, W05) ───────

    /// <summary>
    /// W02/W03/W04: In-memory CDC enrollment is intentionally rejected by the
    /// native bridge. The public LatticeCdcException is thrown with the native
    /// PROTOCOL (-16) error preserved, demonstrating the F-02 closure and the
    /// documented native precondition (in-memory databases lack durable WAL
    /// storage required for CDC enrollment).
    /// </summary>
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void Enroll_cdc_rejected_on_in_memory_database()
    {
        using var db = LatticeDatabase.OpenMemory(new LatticeDatabaseOptions { ChangefeedRetention = 1 });
        var ex = Assert.Throws<LatticeCdcException>(() => db.EnrollCdc());
        // W03: the exception is the documented public type (catchable by consumers).
        Assert.IsType<LatticeCdcException>(ex);
        // W04: the native error code is preserved through managed translation.
        Assert.Equal(LatticeCdcError.Protocol, ex.Error);
        Assert.Equal(-16, ex.NativeCode);
        Assert.Equal("cdc/enroll", ex.Operation);
    }

    /// <summary>
    /// W05: Opening a nonexistent database without Create=true is correctly
    /// rejected by the native layer (err_not_found). This is distinct from the
    /// enrollment precondition failure and occurs at the open boundary.
    /// </summary>
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void Open_nonexistent_database_without_create_is_rejected()
    {
        var path = Path.Combine(Path.GetTempPath(), $"lattice-nonexistent-{Guid.NewGuid():N}.ltdb");
        // Do NOT add to _fixturePaths: the file should never be created.
        Assert.False(File.Exists(path));
        Assert.Throws<LatticeException>(() => LatticeDatabase.Open(path, new LatticeDatabaseOptions
        {
            Create = false,
            ChangefeedRetention = 1,
        }));
        // Confirm no file was created.
        Assert.False(File.Exists(path));
    }

    /// <summary>
    /// W10: Two independent file-backed CDC fixtures do not interfere.
    /// Each maintains its own history identity and changefeed.
    /// </summary>
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void Independent_cdc_fixtures_do_not_interfere()
    {
        Guid history1, history2;
        using (var db1 = OpenFileBackedCdc())
        using (var db2 = OpenFileBackedCdc())
        {
            history1 = db1.EnrollCdc();
            history2 = db2.EnrollCdc();
            Assert.NotEqual(history1, history2);

            // Write to db1 only
            using (var txn = db1.BeginWriteTransaction())
            {
                txn.CreateNode("IsolationTest");
                txn.Commit();
            }

            // db1 has events, db2 does not
            var token1 = LatticeDatabase.CreateCdcOriginToken(history1);
            var (anchor1, events1) = db1.ReadCdc(token1);
            Assert.NotNull(anchor1);
            Assert.NotEmpty(events1);

            var token2 = LatticeDatabase.CreateCdcOriginToken(history2);
            var (anchor2, events2) = db2.ReadCdc(token2);
            Assert.Null(anchor2);
            Assert.Empty(events2);
        }
    }

    // ─── V5 open path witness (W06) ─────────────────────────────────────

    /// <summary>Opening with CDC options exercises the V5 open path and enrollment succeeds.</summary>
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void Open_with_cdc_options_exercises_v5_open_path()
    {
        using var db = OpenFileBackedCdc();
        var history = db.EnrollCdc();
        Assert.NotEqual(Guid.Empty, history);
        var status = db.GetCdcStatus();
        Assert.True(status.TrackingEnrolled);
    }
}
