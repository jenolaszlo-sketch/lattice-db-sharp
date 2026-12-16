# R-01 — Authority and dependency register

| Authority | Immutable identity | Role and disposition |
| --- | --- | --- |
| A · upstream release | jeffhajewski/latticedb v0.15.0 · 9800159e22e200f2b6888c7c6be1810adb695506 | Patched production baseline. Ancestor of C. |
| B · upstream contribution | jenolaszlo-sketch/latticedb contrib/durable-changefeed-anchors · 5100df162dee2419159fd6893bcfca861059c6b2 | Live ref, ancestor of C, contains v5 groundwork. [PR #26](https://github.com/jeffhajewski/latticedb/pull/26). |
| C · native S01 | jenolaszlo-sketch/latticedb cdc/v1-native-bridge-s01 · f5ff5c87f13c7b465be8ab5beb9d2dd30db7dace | Exact live/local ref and source verified. G01 failed. [Hosted run](https://github.com/jenolaszlo-sketch/latticedb/actions/runs/49551957088). |
| D · managed S02 | jenolaszlo-sketch/lattice-db-sharp cdc/v2-managed-interop-s02-clean · 5c15962d31e1da4b549efe4138f79fe90ce87e76 | Exact live starting ref. G02 zero jobs. Source corrections preserved separately. |
| E · sealed authority | 390e15b0371f3f07b4864661e56a0755868c4da3 and f13ffe3f5bc120139e867749df783b26574d649c | Owner's private research custody. Both seals passed. S01 acceptance precedes S02, and S03 follows accepted G02. |

See the [dependency decision](D-P03-CDC-NATIVE-DEPENDENCY-INTEGRATION.md).
