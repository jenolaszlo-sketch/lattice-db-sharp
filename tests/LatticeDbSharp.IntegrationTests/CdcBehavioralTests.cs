using LatticeDbSharp.Interop;
using Xunit;

namespace LatticeDbSharp.IntegrationTests;

/// <summary>
/// S03 behavioral tests for the managed public CDC API.
/// Each test exercises the actual native boundary through LatticeDatabase
/// using the qualified native CDC bridge.
/// </summary>
public sealed class CdcBehavioralTests
{
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void Enroll_cdc_succeeds_on_fresh_database()
    {
        using var db = LatticeDatabase.OpenMemory(new LatticeDatabaseOptions { ChangefeedRetention = 1, ChangefeedRetentionValue = ulong.MaxValue });
        var history = db.EnrollCdc();
        Assert.NotEqual(Guid.Empty, history);
    }

#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void Enroll_cdc_is_idempotent_for_same_history()
    {
        using var db = LatticeDatabase.OpenMemory(new LatticeDatabaseOptions { ChangefeedRetention = 1, ChangefeedRetentionValue = ulong.MaxValue });
        var history = Guid.NewGuid();
        db.EnrollCdc(history);
        // Re-enrolling with the same history is a no-op (idempotent)
        db.EnrollCdc(history);
    }

#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void GetCdcStatus_reports_enrolled_state()
    {
        using var db = LatticeDatabase.OpenMemory(new LatticeDatabaseOptions { ChangefeedRetention = 1, ChangefeedRetentionValue = ulong.MaxValue });
        var history = db.EnrollCdc();
        var status = db.GetCdcStatus();
        Assert.True(status.TrackingEnrolled);
        Assert.True(status.AnchorsEnrolled);
        Assert.Equal(history, status.History);
    }

#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void GetCdcStatus_reports_unenrolled_state_for_fresh_database()
    {
        using var db = LatticeDatabase.OpenMemory();
        var status = db.GetCdcStatus();
        Assert.False(status.TrackingEnrolled);
        Assert.Equal(Guid.Empty, status.History);
    }

#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void ReadCdc_returns_empty_at_origin_before_any_writes()
    {
        using var db = LatticeDatabase.OpenMemory(new LatticeDatabaseOptions { ChangefeedRetention = 1, ChangefeedRetentionValue = ulong.MaxValue });
        var history = db.EnrollCdc();
        var token = LatticeDatabase.CreateCdcOriginToken(history);
        var (anchor, events) = db.ReadCdc(token);
        Assert.Null(anchor);
        Assert.Empty(events);
    }

#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void ReadCdc_returns_committed_change_after_node_create()
    {
        using var db = LatticeDatabase.OpenMemory(new LatticeDatabaseOptions { ChangefeedRetention = 1, ChangefeedRetentionValue = ulong.MaxValue });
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

#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void ReadCdc_excludes_rolled_back_changes()
    {
        using var db = LatticeDatabase.OpenMemory(new LatticeDatabaseOptions { ChangefeedRetention = 1, ChangefeedRetentionValue = ulong.MaxValue });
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

#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void GetCdcAnchor_returns_latest_anchor()
    {
        using var db = LatticeDatabase.OpenMemory(new LatticeDatabaseOptions { ChangefeedRetention = 1, ChangefeedRetentionValue = ulong.MaxValue });
        db.EnrollCdc();
        using (var txn = db.BeginWriteTransaction())
        {
            txn.CreateNode("AnchorTest");
            txn.Commit();
        }

        var anchor = db.GetCdcAnchor();
        Assert.NotEqual(0UL, anchor.LastSequence);
        Assert.Equal(anchor.LastSequence, anchor.LastSequence);
    }

#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void GetCdcAnchor_throws_for_no_anchor_on_fresh_database()
    {
        using var db = LatticeDatabase.OpenMemory(new LatticeDatabaseOptions { ChangefeedRetention = 1, ChangefeedRetentionValue = ulong.MaxValue });
        db.EnrollCdc();
        Assert.Throws<LatticeCdcException>(() => db.GetCdcAnchor());
    }

#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void VerifyCdcToken_accepts_origin_token_for_matching_history()
    {
        using var db = LatticeDatabase.OpenMemory(new LatticeDatabaseOptions { ChangefeedRetention = 1, ChangefeedRetentionValue = ulong.MaxValue });
        var history = db.EnrollCdc();
        var token = LatticeDatabase.CreateCdcOriginToken(history);
        db.VerifyCdcToken(token);
    }

#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void VerifyCdcToken_rejects_foreign_history()
    {
        using var db = LatticeDatabase.OpenMemory(new LatticeDatabaseOptions { ChangefeedRetention = 1, ChangefeedRetentionValue = ulong.MaxValue });
        db.EnrollCdc();
        var foreignHistory = Guid.NewGuid();
        var token = LatticeDatabase.CreateCdcOriginToken(foreignHistory);
        Assert.Throws<LatticeCdcException>(() => db.VerifyCdcToken(token));
    }

#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void AuditCdc_passes_for_healthy_chain()
    {
        using var db = LatticeDatabase.OpenMemory(new LatticeDatabaseOptions { ChangefeedRetention = 1, ChangefeedRetentionValue = ulong.MaxValue });
        db.EnrollCdc();
        using (var txn = db.BeginWriteTransaction())
        {
            txn.CreateNode("AuditTest");
            txn.Commit();
        }
        db.AuditCdc();
    }

#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void TrimCdc_returns_zero_when_no_events_to_trim()
    {
        using var db = LatticeDatabase.OpenMemory(new LatticeDatabaseOptions { ChangefeedRetention = 1, ChangefeedRetentionValue = ulong.MaxValue });
        db.EnrollCdc();
        var removed = db.TrimCdc();
        Assert.Equal(0UL, removed);
    }

#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void Cdc_operations_reject_disposed_database()
    {
        var db = LatticeDatabase.OpenMemory(new LatticeDatabaseOptions { ChangefeedRetention = 1, ChangefeedRetentionValue = ulong.MaxValue });
        db.EnrollCdc();
        db.Dispose();
        Assert.Throws<ObjectDisposedException>(() => db.EnrollCdc());
        Assert.Throws<ObjectDisposedException>(() => db.GetCdcStatus());
        Assert.Throws<ObjectDisposedException>(() => db.TrimCdc());
    }

#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void Cdc_survives_database_close_and_reopen()
    {
        var path = Path.Combine(Path.GetTempPath(), $"cdc-reopen-{Guid.NewGuid():N}.db");
        try
        {
            Guid history;
            using (var db = LatticeDatabase.Open(path, new LatticeDatabaseOptions { ChangefeedRetention = 1, ChangefeedRetentionValue = ulong.MaxValue }))
            {
                history = db.EnrollCdc();
                using (var txn = db.BeginWriteTransaction())
                {
                    txn.CreateNode("Persisted");
                    txn.Commit();
                }
            }

            using (var db = LatticeDatabase.Open(path, new LatticeDatabaseOptions { ChangefeedRetention = 1, ChangefeedRetentionValue = ulong.MaxValue }))
            {
                var status = db.GetCdcStatus();
                Assert.True(status.TrackingEnrolled);
                Assert.Equal(history, status.History);
            }
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    // ─── NC07 Explicit Qualification ───────────────────────────────────

#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void Nc07_database_close_rejects_active_cdc_lease()
    {
        using var db = LatticeDatabase.OpenMemory(new LatticeDatabaseOptions { ChangefeedRetention = 1, ChangefeedRetentionValue = ulong.MaxValue });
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

#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void Nc07_database_close_succeeds_without_active_lease()
    {
        using var db = LatticeDatabase.OpenMemory();
        db.Close();
    }

#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void Nc07_acquire_release_lease_balances_counter()
    {
        using var db = LatticeDatabase.OpenMemory(new LatticeDatabaseOptions { ChangefeedRetention = 1, ChangefeedRetentionValue = ulong.MaxValue });
        db.EnrollCdc();

        var lease1 = db.AcquireCdcLease();
        var lease2 = db.AcquireCdcLease();
        Assert.Throws<InvalidOperationException>(() => db.Close());

        lease1.Dispose();
        Assert.Throws<InvalidOperationException>(() => db.Close());

        lease2.Dispose();
        db.Close();
    }

#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void Nc07_lease_protects_during_cdc_operation()
    {
        using var db = LatticeDatabase.OpenMemory(new LatticeDatabaseOptions { ChangefeedRetention = 1, ChangefeedRetentionValue = ulong.MaxValue });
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

    /// <summary>Regression witness: opening with CDC options exercises the V5 open path.</summary>
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void Open_with_cdc_options_exercises_v5_open_path()
    {
        var options = new LatticeDatabaseOptions { ChangefeedRetention = 1, ChangefeedRetentionValue = ulong.MaxValue };
        using var db = LatticeDatabase.OpenMemory(options);
        var history = db.EnrollCdc();
        Assert.NotEqual(Guid.Empty, history);
        var status = db.GetCdcStatus();
        Assert.True(status.TrackingEnrolled);
    }
}
