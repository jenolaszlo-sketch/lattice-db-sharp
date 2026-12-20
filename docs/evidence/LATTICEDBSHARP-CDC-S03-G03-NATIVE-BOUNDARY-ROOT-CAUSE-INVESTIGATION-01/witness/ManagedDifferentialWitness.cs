// LATTICEDBSHARP-CDC-S03-G03-NATIVE-BOUNDARY-ROOT-CAUSE-INVESTIGATION-01
// Deliverable D12 - Managed/native differential witness.
//
// Matches the C ABI witness (D09) scenario-for-scenario through the managed
// public API, against the SAME locally built native artifact:
//   M1: file-backed V5 open (Create=true, ChangefeedRetention=All) -> EnrollCdc
//       => expect success, then node create/commit, GetCdcStatus shows
//          TrackingEnrolled and LastSequence > 0.
//   M2: in-memory V5 open -> EnrollCdc => expect the F-01 failure
//       (LatticeCdcException with Error=Protocol, NativeCode=-16).
//   M3: in-memory V5 open, default retention -> EnrollCdc => expect Disabled (-3).
//
// This isolates the F-01 cause to database placement (in-memory vs file-backed)
// with every other managed input held identical.
//
// The native library is located through LATTICEDBSHARP_NATIVE_LIBRARY.
// Exit 0 = all expectations held; 1 = expectation violated.

using System;
using System.IO;
using LatticeDbSharp;

internal static class Program
{
    private static int _failures;

    private static void Expect(string label, bool condition)
    {
        Console.WriteLine($"{(condition ? "PASS" : "FAIL")} {label}");
        if (!condition) _failures++;
    }

    private static LatticeDatabaseOptions V5All() => new LatticeDatabaseOptions
    {
        Create = true,
        ChangefeedRetention = 1,
    };

    private static int Main()
    {
        var nativeLibrary = Environment.GetEnvironmentVariable("LATTICEDBSHARP_NATIVE_LIBRARY");
        Console.WriteLine($"native library: {nativeLibrary}");
        Console.WriteLine($"LatticeNative.PinnedCommit = {LatticeNative.PinnedCommit}");
        Expect("M0 native library available", LatticeNative.IsAvailable);
        Expect("M0 CDC capabilities available", LatticeNative.IsCdcAvailable);

        // ---- M1: file-backed enrollment (differential positive) ----
        var workDir = AppContext.BaseDirectory;
        var path = Path.Combine(workDir, $"managed-witness-{Guid.NewGuid():N}.ltdb");
        try
        {
            Guid history;
            using (var db = LatticeDatabase.Open(path, V5All()))
            {
                history = db.EnrollCdc();
                Console.WriteLine("M1 EnrollCdc(file) succeeded");
                Expect("M1 file-backed enrollment succeeds", true);

                using (var txn = db.BeginWriteTransaction())
                {
                    txn.CreateNode("Witness");
                    txn.Commit();
                }

                var status = db.GetCdcStatus();
                Console.WriteLine(
                    $"M1 status retention={status.RetentionMode} tracking={status.TrackingEnrolled} anchors={status.AnchorsEnrolled} lastSeq={status.LastSequence}");
                Expect("M1 status reports tracking enrolled", status.TrackingEnrolled);
                Expect("M1 status reports anchors enrolled", status.AnchorsEnrolled);
                Expect("M1 status reports last_sequence > 0", status.LastSequence > 0);
                Expect("M1 status history matches enrolled identity", status.History == history);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"M1 unexpected exception: {ex.GetType().Name}: {ex.Message}");
            Expect("M1 file-backed enrollment succeeds", false);
        }
        finally
        {
            foreach (var suffix in new[] { "", "-wal", "-journal" })
            {
                var p = path + suffix;
                if (File.Exists(p)) File.Delete(p);
            }
        }

        // ---- M2: F-01 reproduction on in-memory ----
        try
        {
            using var db = LatticeDatabase.OpenMemory(V5All());
            db.EnrollCdc();
            Console.WriteLine("M2 EnrollCdc(:memory:) unexpectedly succeeded");
            Expect("M2 in-memory enrollment reproduces F-01 failure", false);
        }
        catch (Exception ex)
        {
            // F-02 observation: EnrollCdc throws the INTERNAL NativeCdcException,
            // not the public LatticeCdcException, so callers cannot catch CDC
            // failures by the documented public type. Classify by runtime type.
            Console.WriteLine($"M2 EnrollCdc(:memory:) threw {ex.GetType().Name}: {ex.Message}");
            Expect("M2 in-memory enrollment fails", true);
            Expect("M2 failure is PROTOCOL (-16) (message 'cdc/enroll: Protocol')",
                ex.Message.Contains("Protocol", StringComparison.Ordinal));
            Expect("F-02 public API leaks internal NativeCdcException (not LatticeCdcException)",
                ex.GetType().Name == "NativeCdcException");
        }

        // ---- M3: negative control - default retention on in-memory ----
        try
        {
            using var db = LatticeDatabase.OpenMemory(new LatticeDatabaseOptions { Create = true });
            db.EnrollCdc();
            Console.WriteLine("M3 EnrollCdc(:memory:, default retention) unexpectedly succeeded");
            Expect("M3 retention-off enrollment is DISABLED (-3)", false);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"M3 EnrollCdc(:memory:, default retention) threw {ex.GetType().Name}: {ex.Message}");
            Expect("M3 retention-off enrollment is DISABLED (-3)",
                ex.Message.Contains("Disabled", StringComparison.Ordinal));
        }

        Console.WriteLine();
        Console.WriteLine($"=== managed differential witness summary: {_failures} failure(s) ===");
        return _failures == 0 ? 0 : 1;
    }
}
