# D-F01 Â· Evidence admission and integrity

All six pinned Git objects were recovered from their private GitHub origins into separate bare stores on D:. Each clone passed full fsck, had no alternate object store and matched both its commissioned commit and the tree identity admitted in QUAL-02. Both INV-01 sealing verifiers passed. The nine canonical workspaces were snapshotted before admission. [Repository IDs, manifests and verifier output](../evidence/admission.json) Â· [Initial snapshots](../evidence/before.json)

| Baseline | Full commit | Full tree |
|---|---|---|
| INV-01 | 71c91043b5bf26937217c290cee754bb081be39d | dca20a8210f417e2554f875bd8c2fa8a820fd921 |
| CONTRACT-01 | 9e0c4d891892b98ca7d187b438a34292a8f2f929 | e0ac7b520bea5cb91dd646ec3e88cb847649085d |
| QUAL-01 | 9b6cc3507fd972595ebaddfb215febc7e0a989ea | f3b116a36b238251228669e7bf2a18fb00a7c02b |
| REFINE-01 | c7fa5b03ddc4ae46adbd93ecb12a3b674fe75662 | 652596230c1ceb7ca18aeb69573ffe9fe53938de |
| REFINE-REM-01 | d62755ba6af54ce83f270bd1bdd19704d1fcfb4a | 8117ea6c317763b6493fb07f6edb62509b615cb7 |
| QUAL-02 | d54b190b7009f21ea4a93289e074d415e01b2435 | c8fcd2a74295fead7becd2e0e49aa68658e8e703 |

**Provenance.** The original QUAL-01 result blob is empty. The REFINE-01 and incomplete REM-01 source objects survive without their original result JSON. QUAL-02's replays of those programs are historical reconstructions. The remediated candidate's original result file and QUAL-02's independent repeat are distinguishable. The two Q01 rows for generation reuse/stale evidence explain the apparent duplicate. CE-Q5-1 was withdrawn after reconstruction of the broken-link control. The original implementation findings stay open or otherwise retain their source status.

The REM continuation has the incomplete candidate as its direct parent. It has a recoverable private remote despite the earlier â€œno remoteâ€ seal. Its final Markdown and JSON ledgers disagree on entry IDs and disposition. Four claimed D-REM documents and the claimed machine-readable traceability are missing. Its final evidence manifest verifies what it lists. The normative documents did not change between the incomplete baseline and continuation. The model's summary excludes the four mis-scored weak controls. Historic full-chain â€œmeasurementsâ€ comprise arithmetic and empty-state model checks. These limitations are carried from the pinned QUAL-02 admission, history replay, findings and terminal reports. The new research accepts none of the projected passes as qualification.

**Manifest policy.** Reports distinguish exact blobs, CRLF and equivalent mixed checkout forms. INV-01's two append-only ledgers are checked by historical insertion-only verifiers. No source was normalized in place. The modified QUAL-01 result and untracked REFINE replay were recorded separately from immutable Git inputs. Admission used exact pinned sources. The FEAS-01 manifest covers the commission, executable models, raw observations and reports. The separate post-push receipt verifies the enclosing commit without a self-referential hash.
