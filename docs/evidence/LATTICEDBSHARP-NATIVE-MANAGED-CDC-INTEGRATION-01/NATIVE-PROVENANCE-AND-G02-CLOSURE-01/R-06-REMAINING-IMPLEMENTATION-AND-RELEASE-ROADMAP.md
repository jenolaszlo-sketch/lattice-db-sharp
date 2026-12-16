# R-06 — Remaining engineering and release roadmap

Every stage requires acceptance of its predecessor, exact preservation, traceable qualification and independent assurance. Recover G01 then G02 before implementing later stages. The owner controls S03 admission and later publication.

| Stage · prerequisite | Implementation | Required evidence and owner decisions |
| --- | --- | --- |
| S03 · G02 | Managed batch reader, typed models, explicit bounded read, status, token verification | T03 and NC09–NC11, independent event/transaction equality, certified empty/end; G03 accepts the batch reader. |
| S04 · G03 | Streaming, cancellation and drained async disposal | T04 and NC12–NC14, virtual time and native read/cancel/drain traces. |
| S05 · G04 | Recovery and checkpoints, canonical codec, CAS and lineage validation | T05 and NC15–NC18, restart and durable reconciliation. |
| S06 · G05 | Subscriptions, retries, identity registry and retirement | T06 and NC19–NC22, state transitions and checkpoint/ack races. |
| S07 · G06 | Synchronization and delivery examples, exclusive fence and transactional outbox | T07 and NC23–NC25, projection parity, cuts and dispatch ledger. |
| S08 · G07 | Diagnostics and costs, CDC-off/on versus legacy | T08 and NC26–NC28, H3 scope, disclosure controls and owner-approved cost envelope. |
| S09 · G08 | Packaging and migration, per-RID provenance, private package and rollback rehearsal | T09 and NC29–NC31, H2 recheck and H3 scope, ApiCompat, clean consumers, accepted storage/migration disposition. |
| S10 · G09 | Independent qualification, frozen pairing and separate downstream assessments | T10 and NC32–NC35, H3 scope, reexecution, closed survivors, evidence and owner review. |

G10 evidence precedes separate publication authorization. Andirit refresh and persistence, OpenCode, and Policy Store resume under later commissions after publication and dependency qualification.
