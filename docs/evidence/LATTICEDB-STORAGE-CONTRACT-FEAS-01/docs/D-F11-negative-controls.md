# D-F11 Â· Independent oracle and negative controls

The independent observable-history oracle supplies expected results to the scorer. Recovery has no access to the caller ledger. Mutation controls exercise both the history predicates and the result-recording path. The Q2-F01 histories are a useful paired test because even a perfect parser observes the same provisional record in both. The good and deliberately defective results are scoped to a **specific history**; a sound single local policy for the whole ambiguous class is impossible.

| Mutation exercised | Failure the scorer must detect |
|---|---|
| Omit successfully observed T | False successful empty prefix in the restored history |
| Promote a provisional record | Prohibited certified T in the intact B2 history |
| Treat any checksum-valid record as current | Authentic saved U passes integrity and loses T |
| Accept old authority as current | Old positive/negative projection evades a local freshness check |
| Infer commitment from nonempty evidence | Provisional record has the same count as the confirmed record |
| Refuse all ambiguous cases | A refusal after an ordinary intact B2 kill fails progress |
| Retire old authority before activation | No recoverable generation at an intact kill |
| Write before the verdict | Pre-verdict persistent mutation recorded even if contents could later be restored |
| Derive the expected frontier from surviving evidence | Defective oracle accepts an omission that the historical oracle rejects |
| Compute a mutant and score the normal result | Scorer operand differs from the computed mutation |

Each row in `core.json/mutations` records source fixture/trace, expected result, the actually produced defective value, the good control, and both scoring decisions. The last mutation checks the identity of the value reaching the scorer and the independent rejected result. An absent score cannot pass. The program records all controls before evaluating its process exit gate. Lifecycle, platform and implementation work beyond the modeled contracts receives no assurance from these controls.
