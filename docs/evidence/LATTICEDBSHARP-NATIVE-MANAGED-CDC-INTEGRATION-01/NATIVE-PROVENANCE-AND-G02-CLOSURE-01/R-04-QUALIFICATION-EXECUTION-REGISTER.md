# R-04 — Qualification execution register

Native f5ff5c87f13c7b465be8ab5beb9d2dd30db7dace. GitHub run 49551957088 and all ten jobs concluded success. Each required native host used the exact source SHA and Zig 0.16.0. Underlying statuses come from independently digested result archives and provider logs. [Native workflow run](https://github.com/jenolaszlo-sketch/latticedb/actions/runs/49551957088).

| Hosted job | Job ID | Results archive ID | Observed command outcome |
| --- | --- | --- | --- |
| Native Windows x64 | 152568307786 | 16885483344 | Format, integration and crash failed. Compile/shared/unit/fuzz passed. |
| Native Linux x64 | 152568308132 | 16884658656 | Format, integration and crash failed. Compile/shared/unit/fuzz passed. |
| Native macOS ARM64 | 152568308281 | 16885693988 | Format, integration and crash failed. Compile/shared/unit/fuzz passed. |
| C ABI Linux x64 | 152574636491 | 16884059278 | Compiled. Status sentinel failed and transaction read aborted. |
| Python 3.12 | 152574636571 | 16886630023 | 17 discovered, 10 passed before abort on the eleventh, six subsequent outcomes unexecuted. |
| TypeScript Node 20 | 152574636579 | 16886170343 | tsc passed. CDC suite failed to compile under the test runner. Other seven suites passed 169 tests. |
| Python 3.9 | 152574636587 | 16885138592 | 17 discovered, 10 passed before abort on the eleventh, six subsequent outcomes unexecuted. |
| Java 21 | 152574636612 | 16884879925 | 72 passed, zero errors/skips in that binding suite. |
| Go | 152574636639 | 16884269408 | Two packages reported success. Individual case counts not established. |
| Python 3.11 | 152574636706 | 16883729872 | 17 discovered, 10 passed before abort on the eleventh, six subsequent outcomes unexecuted; ruff and mypy passed. |

The three shared archive IDs were 16885478319 (Windows), 16885816687 (Linux) and 16885614242 (macOS). Their provider metadata was captured. The Linux archive was verified in its consumer log. The ten result archives were byte-verified and retained locally in private custody. Checkout/build provenance and missing certification details are in [D-P02](D-P02-NATIVE-PROVENANCE-AND-G01-RECONCILIATION.md) and [R-08](R-08-EVIDENCE-PRESERVATION-MANIFEST.md).

| Managed revision | Run | Jobs / eligible results |
| --- | --- | --- |
| 9bb59f82a351b566e27706012f6eb64883a2df81 | [49757707478](https://github.com/jenolaszlo-sketch/lattice-db-sharp/actions/runs/49757707478) | Zero jobs, no artifacts or test executions. |
| 5c15962d31e1da4b549efe4138f79fe90ce87e76 | [49765760944](https://github.com/jenolaszlo-sketch/lattice-db-sharp/actions/runs/49765760944) | Zero jobs, no artifacts or test executions. |
| 47c3c4aa94f84c03a304f2c7446b6b9489360a7e | Static graph and source/API checks | Historical dependency rejected, corrected graph accepted, injected bad dependency rejected. All hosted G02 slots remain unexecuted. |
