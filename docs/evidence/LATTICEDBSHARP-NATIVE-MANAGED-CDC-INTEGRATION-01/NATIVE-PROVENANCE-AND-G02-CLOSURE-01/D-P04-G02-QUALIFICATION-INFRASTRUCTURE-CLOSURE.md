# D-P04 — G02 workflow admission correction

Both GitHub annotations identify line 148, column 12. Job cabi-test depends on undefined job native-linux-x64. Both exact revisions contain workflow blob f3c27634c513949b3f92a022be6483d82335ab34. Their check suites (134497177993, 134518300632) contain zero check runs. [Run 49757707478](https://github.com/jenolaszlo-sketch/lattice-db-sharp/actions/runs/49757707478) and [run 49765760944](https://github.com/jenolaszlo-sketch/lattice-db-sharp/actions/runs/49765760944).

The fix names native-ubuntu-x64. The parsed graph check rejected each original, accepted the repaired graph, and rejected an injected undefined dependency. Hosted admission remains unexecuted.

The old workflow selects production native inputs, uses a runtime variable where test projects require a compile-time property, omits the unit project containing the four historic NC07 cases, collects no explicit TRX, and substitutes a second managed test invocation for a real C harness. Qualification still requires native Linux x64, Windows x64, macOS ARM64, isolated .NET 8 and 10 runs, T02, NC06–NC08, H2, loaded binary provenance, actual ABI probes, compatibility and mandatory discovery/result validation. Required controls for wrong revision/library, exports, ABI, absent/skipped tests and evidence identity remain open.
