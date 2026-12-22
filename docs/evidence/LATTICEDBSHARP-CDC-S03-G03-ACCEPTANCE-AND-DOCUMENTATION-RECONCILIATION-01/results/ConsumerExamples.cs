// LATTICEDBSHARP-CDC-S03-G03-ACCEPTANCE-AND-DOCUMENTATION-RECONCILIATION-01
// AR-D16 consumer usage examples — compilation + execution verification.
// These mirror the README "Change data capture (CDC)" examples exactly and are
// compiled against the qualified public LatticeDbSharp API. They are diagnostic
// verification code, not part of the product or the qualified test suite.

using System;
using System.IO;
using LatticeDbSharp;

internal static class ConsumerExamples
{
    private static int Main()
    {
        var dir = Path.Combine(Path.GetTempPath(), "lattice-ia-ar-examples-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var dbPath = Path.Combine(dir, "changes.ltdb");
        int failures = 0;
        try
        {
            // ---- Example 1: create a file-backed database and enroll CDC ----
            using (var db = LatticeDatabase.Open(
                       dbPath,
                       new LatticeDatabaseOptions
                       {
                           Create = true,
                           ChangefeedRetention = (byte)LatticeCdcRetention.All,
                       }))
            {
                Guid history = db.EnrollCdc();
                LatticeCdcStatus status = db.GetCdcStatus();
                if (!status.TrackingEnrolled || status.History != history)
                {
                    Console.WriteLine("FAIL example 1: enrolled status mismatch");
                    failures++;
                }
                else
                {
                    Console.WriteLine("PASS example 1: file-backed create + enroll");
                }
            }

            // ---- Example 2: reopen an existing database without recreation ----
            using (var db = LatticeDatabase.Open(
                       dbPath,
                       new LatticeDatabaseOptions
                       {
                           ChangefeedRetention = (byte)LatticeCdcRetention.All,
                       }))
            {
                LatticeCdcStatus status = db.GetCdcStatus();
                if (!status.TrackingEnrolled)
                {
                    Console.WriteLine("FAIL example 2: reopen lost enrolled state");
                    failures++;
                }
                else
                {
                    Console.WriteLine("PASS example 2: reopen preserves CDC state");
                }
            }

            // ---- Example 3: handle the public CDC exception contract ----
            using (var db = LatticeDatabase.OpenMemory(
                       new LatticeDatabaseOptions { ChangefeedRetention = (byte)LatticeCdcRetention.All }))
            {
                try
                {
                    db.EnrollCdc();
                    Console.WriteLine("FAIL example 3: in-memory enrollment unexpectedly succeeded");
                    failures++;
                }
                catch (LatticeCdcException ex)
                {
                    // ex.Error      - managed classification (LatticeCdcError)
                    // ex.Operation  - originating operation, e.g. "cdc/enroll"
                    // ex.NativeCode - raw native code (-16 under the current native revision)
                    Console.WriteLine($"PASS example 3: caught {ex.Error} (native {ex.NativeCode}) op={ex.Operation}");
                }
            }
        }
        finally
        {
            foreach (var f in Directory.GetFiles(dir, "changes.ltdb*"))
            {
                try { File.Delete(f); } catch { /* best effort */ }
            }
            try { Directory.Delete(dir, true); } catch { /* best effort */ }
        }

        Console.WriteLine(failures == 0 ? "ALL EXAMPLES PASS" : $"{failures} EXAMPLE FAILURE(S)");
        return failures == 0 ? 0 : 1;
    }
}
