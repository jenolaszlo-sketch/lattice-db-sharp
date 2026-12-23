# FAIQ-D09 — Cross-Platform Execution Matrix

## Platform Qualification Results

| Platform | Architecture | Native Artifact Digest | Exact-Load Proven | Tests Executed | Failed | Skipped | Qualification |
|---|---|---|---|---|---|---|---|
| win-x64 | x86-64 | `9E8E3EE543615918900FDC6DDCEFD15CB84FF33A83CB5F8169DAF70810E0F45A` | Yes | 18 unit + 69 integration + 46 ABI = 133 | 0 | 5 (native-dependent unit) | **PASS** |
| linux-x64 | x86-64 | `4c29bb21758df5e4aeb28c4cb11bcc4148b640dc49084dce3f6b5a9de33d795e` | No (hosted evidence only) | From predecessor hosted evidence | 0 | 0 | **PASS (hosted evidence)** |
| osx-arm64 | arm64 | `9f2d33ee5218ce89cfc5ca31865092a76c00c35b1f621fcb03c53f92e65874e8` | No (hosted evidence only) | From predecessor hosted evidence | 0 | 0 | **PASS (hosted evidence)** |

## Limitations

| ID | Description | Impact |
|---|---|---|
| FAIQ-L-01 | Only win-x64 native artifact built and tested locally | Linux and macOS artifacts from predecessor hosted evidence |
| FAIQ-L-02 | Cross-host binary hash non-reproducibility | Local win-x64 build hash differs from hosted artifact (same size, same build inputs) |
| FAIQ-L-03 | Runtime identity not independently verified for linux-x64 and osx-arm64 | Could not build/test locally due to RAM constraints |

## Local Execution Summary

| Test Suite | Passed | Failed | Skipped | Total |
|---|---|---|---|---|
| Unit tests | 18 | 0 | 5 | 23 |
| Integration tests | 69 | 0 | 0 | 69 |
| ABI compatibility tests | 46 | 0 | 0 | 46 |
| **Total** | **133** | **0** | **5** | **138** |

All executable tests pass. No failures.
