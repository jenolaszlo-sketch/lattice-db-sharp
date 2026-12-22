// LATTICEDBSHARP-CDC-S03-G03-MANAGED-BOUNDARY-INDEPENDENT-ASSURANCE-01
// Independent assurance witness suite (IW-01 .. IW-07).
//
// These witnesses are authored independently of the predecessor's W01-W14.
// They reference ONLY the public LatticeDbSharp API surface (external-consumer
// perspective). They are diagnostic/evidence code and are NOT part of the
// qualified test suite.
//
// Modes:
//   default        - run the full in-process witness suite (IW-01..IW-04, IW-06, IW-07)
//   write <path>   - IW-05 phase 1: enroll + commit, then exit (process boundary)
//   read  <path>   - IW-05 phase 2: reopen a DIFFERENT process, verify durability
//
// Exit code 0 = all executed witnesses passed; 1 = at least one failed.

using System;
using System.IO;
using System.Reflection;
using LatticeDbSharp;

internal static class IndependentWitness
{
    private static int _failures;
    private static int _executed;

    private static void Expect(string id, string label, bool condition)
    {
        _executed++;
        Console.WriteLine($"{(condition ? "PASS" : "FAIL")} {id}: {label}");
        if (!condition) _failures++;
    }

    private static LatticeDatabaseOptions CdcFileOptions(bool create) => new LatticeDatabaseOptions
    {
        Create = create,
        ChangefeedRetention = (byte)LatticeCdcRetention.All,
    };

    private static int Main(string[] args)
    {
        var nativeLibrary = Environment.GetEnvironmentVariable("LATTICEDBSHARP_NATIVE_LIBRARY");
        Console.WriteLine($"[ia-witness] native library: {nativeLibrary ?? "<unset>"}");
        Console.WriteLine($"[ia-witness] pinned native commit: {LatticeNative.PinnedCommit}");
        Console.WriteLine($"[ia-witness] native available: {LatticeNative.IsAvailable}, cdc available: {LatticeNative.IsCdcAvailable}");

        if (!LatticeNative.IsAvailable || !LatticeNative.IsCdcAvailable)
        {
            Console.WriteLine("[ia-witness] FATAL: native CDC library not available; witnesses cannot execute.");
            return 2;
        }

        if (args.Length >= 1 && args[0] == "write")
        {
            return WritePhase(args.Length >= 2 ? args[1] : throw new ArgumentException("path required"));
        }
        if (args.Length >= 1 && args[0] == "read")
        {
            return ReadPhase(args.Length >= 2 ? args[1] : throw new ArgumentException("path required"));
        }

        RunInProcessSuite();
        Console.WriteLine();
        Console.WriteLine($"[ia-witness] executed={_executed} failures={_failures}");
        return _failures == 0 ? 0 : 1;
    }

    // ---- IW-05 phase 1: enroll + commit, then exit (separate process) ----
    private static int WritePhase(string path)
    {
        using var db = LatticeDatabase.Open(path, CdcFileOptions(create: true));
        var history = db.EnrollCdc();
        using (var txn = db.BeginWriteTransaction())
        {
            txn.CreateNode("IaWitnessPersisted");
            txn.Commit();
        }
        var status = db.GetCdcStatus();
        // Emit the history so the read phase can verify identity continuity.
        Console.WriteLine($"IA_WRITE_HISTORY={history}");
        Console.WriteLine($"IA_WRITE_LASTSEQ={status.LastSequence}");
        Console.WriteLine($"IA_WRITE_TRACKING={status.TrackingEnrolled}");
        return 0;
    }

    // ---- IW-05 phase 2: reopen in a DIFFERENT process, verify durability ----
    private static int ReadPhase(string path)
    {
        if (!File.Exists(path))
        {
            Console.WriteLine("FAIL IW-05: database file does not exist at read phase");
            return 1;
        }
        // Reopen WITHOUT Create=true. If this silently recreated the database,
        // the enrolled history would be lost (fresh enrollment required).
        using var db = LatticeDatabase.Open(path, CdcFileOptions(create: false));
        var status = db.GetCdcStatus();
        Console.WriteLine($"IA_READ_TRACKING={status.TrackingEnrolled}");
        Console.WriteLine($"IA_READ_HISTORY={status.History}");
        Console.WriteLine($"IA_READ_LASTSEQ={status.LastSequence}");

        bool tracking = status.TrackingEnrolled;
        bool anchors = status.AnchorsEnrolled;
        bool hasHistory = status.History != Guid.Empty;
        bool sequencePreserved = status.LastSequence > 0;
        Expect("IW-05", "durable CDC state survives a fresh process boundary (tracking)", tracking);
        Expect("IW-05", "durable CDC state survives a fresh process boundary (anchors)", anchors);
        Expect("IW-05", "durable history identity survives process boundary", hasHistory);
        Expect("IW-05", "committed sequence survives process boundary", sequencePreserved);
        Console.WriteLine();
        Console.WriteLine($"[ia-witness] read-phase executed=4 failures={_failures}");
        return _failures == 0 ? 0 : 1;
    }

    private static void RunInProcessSuite()
    {
        var workDir = Path.GetTempPath();

        // ---- IW-01: in-memory CDC enrollment rejection (config boundary + F-02) ----
        {
            using var db = LatticeDatabase.OpenMemory(new LatticeDatabaseOptions
            {
                ChangefeedRetention = (byte)LatticeCdcRetention.All,
            });
            Exception? caught = null;
            try { db.EnrollCdc(); }
            catch (Exception ex) { caught = ex; }

            Expect("IW-01", "in-memory enrollment is rejected (throws)", caught != null);
            // F-02 discriminating control: the thrown exception MUST be the public
            // LatticeCdcException. If the internal NativeCdcException leaked, this
            // catch would not match and the type checks below would fail.
            Expect("IW-01", "thrown exception is catchable as public LatticeCdcException",
                caught is LatticeCdcException);
            if (caught is LatticeCdcException cdc)
            {
                Expect("IW-01", "error classification is Protocol", cdc.Error == LatticeCdcError.Protocol);
                Expect("IW-01", "native code -16 preserved", cdc.NativeCode == -16);
                Expect("IW-01", "operation identity is cdc/enroll", cdc.Operation == "cdc/enroll");
                // Reflection-based discrimination: confirm the runtime type is a PUBLIC
                // type and is exactly LatticeCdcException (not an internal subtype).
                var runtimeType = caught.GetType();
                Expect("IW-01", "runtime type is public", runtimeType.IsPublic);
                Expect("IW-01", "runtime type is exactly LatticeCdcException",
                    runtimeType == typeof(LatticeCdcException));
                Expect("IW-01", "no inaccessible internal exception type escapes",
                    runtimeType.Assembly == typeof(LatticeCdcException).Assembly && runtimeType.IsPublic);
            }
        }

        // ---- IW-02: file-backed CDC enrollment success (positive) ----
        {
            var path = Path.Combine(workDir, $"ia-witness-iw02-{Guid.NewGuid():N}.ltdb");
            try
            {
                using var db = LatticeDatabase.Open(path, CdcFileOptions(create: true));
                var history = db.EnrollCdc();
                Expect("IW-02", "file-backed enrollment succeeds", history != Guid.Empty);
                var status = db.GetCdcStatus();
                Expect("IW-02", "status reports tracking enrolled", status.TrackingEnrolled);
                Expect("IW-02", "status reports anchors enrolled", status.AnchorsEnrolled);
                Expect("IW-02", "status history matches enrolled identity", status.History == history);
                Expect("IW-02", "retention mode reflects All", status.RetentionMode == (byte)LatticeCdcRetention.All);
            }
            finally { Cleanup(path); }
        }

        // ---- IW-03: nonexistent database without Create is rejected (negative control) ----
        {
            var path = Path.Combine(workDir, $"ia-witness-iw03-{Guid.NewGuid():N}.ltdb");
            Expect("IW-03", "precondition: path does not exist", !File.Exists(path));
            Exception? caught = null;
            try
            {
                using var db = LatticeDatabase.Open(path, CdcFileOptions(create: false));
                db.Dispose();
            }
            catch (Exception ex) { caught = ex; }
            Expect("IW-03", "open without Create on missing path throws", caught != null);
            Expect("IW-03", "missing path was NOT silently created", !File.Exists(path));
        }

        // ---- IW-04: reopen of an EXISTING database without Create preserves state ----
        // Discriminates genuine reopen from silent recreation: a genuinely reopened
        // enrolled database still reports its enrolled history; a recreated one would
        // report unenrolled.
        {
            var path = Path.Combine(workDir, $"ia-witness-iw04-{Guid.NewGuid():N}.ltdb");
            try
            {
                Guid history;
                using (var db = LatticeDatabase.Open(path, CdcFileOptions(create: true)))
                {
                    history = db.EnrollCdc();
                    using (var txn = db.BeginWriteTransaction())
                    {
                        txn.CreateNode("IaWitnessReopen");
                        txn.Commit();
                    }
                }
                // Reopen WITHOUT Create=true.
                using (var db = LatticeDatabase.Open(path, CdcFileOptions(create: false)))
                {
                    var status = db.GetCdcStatus();
                    Expect("IW-04", "reopen preserves enrolled tracking", status.TrackingEnrolled);
                    Expect("IW-04", "reopen preserves history identity", status.History == history);
                    Expect("IW-04", "reopen preserves committed sequence", status.LastSequence > 0);
                }
            }
            finally { Cleanup(path); }
        }

        // ---- IW-06: multiple CDC error paths throw the public exception ----
        {
            var path = Path.Combine(workDir, $"ia-witness-iw06-{Guid.NewGuid():N}.ltdb");
            try
            {
                using var db = LatticeDatabase.Open(path, CdcFileOptions(create: true));
                db.EnrollCdc();

                // GetCdcAnchor on an enrolled-but-empty database: no anchor exists.
                Exception? anchorEx = null;
                try { db.GetCdcAnchor(); }
                catch (Exception ex) { anchorEx = ex; }
                Expect("IW-06", "GetCdcAnchor on empty feed throws public LatticeCdcException",
                    anchorEx is LatticeCdcException);
                if (anchorEx is LatticeCdcException ae)
                {
                    Expect("IW-06", "GetCdcAnchor error is None (native code 2)",
                        ae.Error == LatticeCdcError.None && ae.NativeCode == 2);
                    Expect("IW-06", "GetCdcAnchor runtime type is public LatticeCdcException",
                        ae.GetType() == typeof(LatticeCdcException));
                }

                // VerifyCdcToken with a foreign history must be rejected.
                var foreign = LatticeDatabase.CreateCdcOriginToken(Guid.NewGuid());
                Exception? verifyEx = null;
                try { db.VerifyCdcToken(foreign); }
                catch (Exception ex) { verifyEx = ex; }
                Expect("IW-06", "VerifyCdcToken foreign history throws public LatticeCdcException",
                    verifyEx is LatticeCdcException);
                if (verifyEx is LatticeCdcException ve)
                {
                    Expect("IW-06", "VerifyCdcToken runtime type is public LatticeCdcException",
                        ve.GetType() == typeof(LatticeCdcException));
                    Expect("IW-06", "VerifyCdcToken native code preserved (non-zero)", ve.NativeCode != 0);
                }
            }
            finally { Cleanup(path); }
        }

        // ---- IW-07: error-code mapping consistency (public enum vs native domain) ----
        {
            // The public LatticeCdcError must carry the native CDC result-code values.
            Expect("IW-07", "LatticeCdcError.Empty == 1", (int)LatticeCdcError.Empty == 1);
            Expect("IW-07", "LatticeCdcError.None == 2", (int)LatticeCdcError.None == 2);
            Expect("IW-07", "LatticeCdcError.Disabled == -3", (int)LatticeCdcError.Disabled == -3);
            Expect("IW-07", "LatticeCdcError.Unenrolled == -4", (int)LatticeCdcError.Unenrolled == -4);
            Expect("IW-07", "LatticeCdcError.Protocol == -16", (int)LatticeCdcError.Protocol == -16);
            // LatticeCdcException must be public and constructible by a consumer.
            var exType = typeof(LatticeCdcException);
            Expect("IW-07", "LatticeCdcException is public", exType.IsPublic);
            Expect("IW-07", "LatticeCdcException derives from Exception",
                typeof(Exception).IsAssignableFrom(exType));
            Expect("IW-07", "LatticeCdcException.Error is public",
                exType.GetProperty("Error")?.GetMethod?.IsPublic == true);
            Expect("IW-07", "LatticeCdcException.NativeCode is public",
                exType.GetProperty("NativeCode")?.GetMethod?.IsPublic == true);
            Expect("IW-07", "LatticeCdcException.Operation is public",
                exType.GetProperty("Operation")?.GetMethod?.IsPublic == true);
        }
    }

    private static void Cleanup(string path)
    {
        foreach (var suffix in new[] { "", "-wal", "-journal" })
        {
            var p = path + suffix;
            if (File.Exists(p))
            {
                try { File.Delete(p); } catch { /* best effort */ }
            }
        }
    }
}
