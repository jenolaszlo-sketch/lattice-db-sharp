# OCA-D06 — Zig Toolchain Download Integrity Assessment

## Zig Download Resilience Changes

### Changes Applied (Commits d9ff946, 5060525)
File: eng/Install-Zig.ps1

Original curl invocation:
```
& $curl --fail --location --retry 5 --retry-all-errors --connect-timeout 30 --max-time 600 --show-error --silent --output $archivePath $platform.url
```

Current curl invocation:
```
& $curl --fail --location --retry 15 --retry-all-errors --retry-delay 10 --connect-timeout 30 --max-time 0 --speed-limit 512 --speed-time 120 --continue-at - --show-error --silent --output $archivePath $platform.url
```

### Integrity Verification (Download Integrity vs Download Reliability)

| Question | Finding | Evidence |
|----------|---------|----------|
| Q1: Downloaded archive checked against authoritative pinned checksum? | YES | `zig-toolchains.json` pins SHA-256 per platform; script computes `Get-FileHash` and throws on mismatch |
| Q2: Checksum verification occurs before extraction and execution? | YES | Hash check at lines 44-47 occurs before `Expand-Archive`/`tar -xf` at lines 50-57 |
| Q3: Resumed downloads covered by same verification? | YES | `--continue-at -` resumes partial download; final hash check applies to complete file regardless of resume |
| Q4: Corrupted or incomplete archives rejected? | YES | `--fail` causes curl to fail on HTTP errors; SHA-256 mismatch throws terminating error |
| Q5: Cached archives appropriately validated? | YES | Script removes existing extraction directory (line 29) and recreates from verified bytes; never executes existing extraction without recreation |
| Q6: Interrupted downloads leave reusable or contaminated temp files? | Partially reusable — `--continue-at -` allows resume; corrupted final file caught by SHA-256 check | Partial archive retained in `$toolRoot`; `--continue-at -` enables resume; final file validated by SHA-256 |
| Q7: Retry and workflow timeout behavior bounded? | YES | `--retry 15 --retry-delay 10` bounds retry duration; workflow `timeout-minutes: 60` caps total job duration |
| Q8: Zig version reproducibly pinned? | YES | `zig-toolchains.json` pins version 0.16.0 with per-platform URL and SHA-256 |

## Download Integrity Conclusion
The Zig toolchain download integrity IS verifiably established:
1. Checksum verification occurs against pinned SHA-256 in zig-toolchains.json
2. Verification happens before extraction/execution
3. Resumed downloads are covered by the same final-file verification
4. Corrupted/incomplete archives are rejected by SHA-256 mismatch
5. Cached archives are not trusted; fresh download from verified bytes each run

Download reliability (slow connections causing timeout) was the original problem, now addressed by `--speed-limit`/`--speed-time`/`--continue-at -`/increased retries/workflow timeout. Download integrity was already established and remains established.

## Caveat
The workflow-level 60-minute timeout does not, by itself, prove internal timeout behavior is appropriate. However, the `--speed-limit 512 --speed-time 120` configuration provides a bounded stall detection mechanism, and `--max-time 0` removes the per-attempt hard cap while allowing the workflow timeout to serve as the outer bound.

## Gate Obligations Addressed
OCA-G08 (Zig download integrity assessed): SATISFIED — checksum verification confirmed before extraction; resumed downloads covered; corrupted archives rejected; version reproducibly pinned
