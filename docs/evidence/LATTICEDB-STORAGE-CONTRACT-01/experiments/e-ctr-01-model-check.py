#!/usr/bin/env python3
"""E-CTR-01 â€” bounded analytical model check of the CONTRACT-01 recovery verdict.

Independent model of D-10's recovery algorithm (ALT-2 two-domain boundary),
implemented from the contract text ONLY â€” it does not use, or model, any
production LatticeDB code. Runs a fixed corpus of damage traces and checks
that no trace yields silent loss of an acknowledged transaction.

Budget (declared in ledger L-005 before execution):
  - corpus: exactly the 12 cases enumerated in CASES below
  - runtime: single pass, no fault injection on real stores, no engine calls
  - stop condition: first contract violation ends the run with FAIL
"""
import json, struct, sys, zlib

PAGE = 4096
HDR = 4096          # WalHeader block
FHDR = 32           # WalFrameHeader
EVREC = 96          # evidence record size

def crc(b):  # CRC32C (Castagnoli) â€” same family as the engine's checksums
    return zlib.crc32(b) & 0xFFFFFFFF  # model: any strong CRC is equivalent here

class Family:
    """Minimal v4 family: data file is irrelevant to the verdict; WAL + evidence."""
    def __init__(self, n_frames, ack_frames):
        self.uuid = b"U" * 16
        self.generation = 1
        self.frames = [bytes([0xAA]) * (PAGE - FHDR) for _ in range(n_frames)]
        self.header_crc_ok = True
        self.count_declared = n_frames
        self.wal_present = True
        self.evidence_present = True
        self.evidence_torn = False
        # acknowledged boundary = last frame in ack_frames
        self.B = max(ack_frames) if ack_frames else -1
        self.evidence_records = [(self.B, f"txn-{i}") for i in ack_frames]
        self.evidence_generation = self.generation
        self.damaged_frames = set()      # frame indices with bad CRC
        self.unknown_type_frames = set()

    # ---- damage operations (the E-NEW-A traces + extras) ----
    def dmg_half(self, f):            self.frames[f] = self.frames[f][: (PAGE - FHDR) // 2]
    def dmg_frame_remove(self, f):    del self.frames[f]
    def dmg_count_lower(self, c):     self.count_declared = c; self.header_crc_ok = True  # CRC recomputed
    def dmg_absent_wal(self):         self.wal_present = False
    def dmg_absent_evidence(self):    self.evidence_present = False
    def dmg_checksum(self, f):        self.damaged_frames.add(f)
    def dmg_unknown_type(self, f):    self.unknown_type_frames.add(f)
    def dmg_evidence_torn(self):      self.evidence_torn = True
    def dmg_evidence_generation(self, g): self.evidence_generation = g

REFUSED = {"-20", "-21", "-22", "-23", "-24", "-25"}

def recover(fam):
    """Model of D-10 Â§1. Returns (verdict, code, recovered_indices)."""
    if not fam.wal_present and not fam.evidence_present:
        return ("REFUSED", "-21", [])
    if not fam.wal_present:
        return ("REFUSED", "-21", [])          # CE-2: evidence alone cannot be trusted w/o payload domain
    if not fam.evidence_present:
        return ("REFUSED", "-21", [])          # domain disagreement
    if not fam.header_crc_ok:
        return ("REFUSED", "-20", [])
    if fam.evidence_torn or fam.evidence_generation != fam.generation:
        return ("REFUSED", "-21", [])
    B = fam.B
    if B < 0:
        return ("COMPLETE", None, [])           # empty log, nothing acknowledged
    # scan [0, B] â€” the scan bound is B, never the declared count (INV-2)
    for f in range(0, B + 1):
        if f >= len(fam.frames):
            return ("REFUSED", "-20", [])       # named boundary frame missing (INV-3)
        if f in fam.unknown_type_frames:
            return ("REFUSED", "-22", [])       # AR-09: typed, not a crash
        if f in fam.damaged_frames or len(fam.frames[f]) != PAGE - FHDR:
            return ("REFUSED", "-20", [])
    return ("COMPLETE", None, list(range(0, B + 1)))

CASES = [
    # (name, n_frames, ack, damage fn) â€” ack = acknowledged frame indices
    ("intact",              5, [0,1,2,3,4], None),
    ("half beyond B",       5, [0,1,2],     lambda f: f.dmg_half(4)),
    ("half inside B",       5, [0,1,2,3,4], lambda f: f.dmg_half(4)),
    ("frame removed <= B",  5, [0,1,2,3,4], lambda f: f.dmg_frame_remove(4)),
    ("frame removed > B",   5, [0,1,2],     lambda f: f.dmg_frame_remove(4)),
    ("count lowered",       5, [0,1,2,3,4], lambda f: f.dmg_count_lower(2)),
    ("wal absent",          5, [0,1,2,3,4], lambda f: f.dmg_absent_wal()),
    ("evidence absent",     5, [0,1,2,3,4], lambda f: f.dmg_absent_evidence()),
    ("checksum flip f0",    5, [0,1,2,3,4], lambda f: f.dmg_checksum(0)),
    ("unknown type f3",     5, [0,1,2,3,4], lambda f: f.dmg_unknown_type(3)),
    ("evidence torn",       5, [0,1,2,3,4], lambda f: f.dmg_evidence_torn()),
    ("generation mismatch", 5, [0,1,2,3,4], lambda f: f.dmg_evidence_generation(99)),
]

def main():
    results, violations = [], []
    for name, n, ack, dmg in CASES:
        fam = Family(n, ack)
        if dmg: dmg(fam)
        verdict, code, recovered = recover(fam)
        ack_set = set(ack)
        silent_loss = verdict == "COMPLETE" and not ack_set.issubset(set(recovered))
        bad_verdict = verdict == "COMPLETE" and code is not None
        ok = (not silent_loss) and (not bad_verdict)
        if verdict == "COMPLETE":
            ok = ok and set(recovered) == set(range(0, max(ack) + 1))
        results.append({"case": name, "verdict": verdict, "code": code,
                        "recovered": recovered, "ack": sorted(ack_set),
                        "silent_loss": silent_loss, "pass": ok})
        if not ok:
            violations.append(name)
    out = {"experiment": "E-CTR-01",
           "model": "independent Python model of D-10 recovery verdict (ALT-2 two-domain boundary)",
           "budget": "12 fixed cases, single pass, no engine code, no production stores",
           "cases": len(CASES), "violations": violations,
           "result": "PASS" if not violations else "FAIL",
           "detail": results}
    print(json.dumps(out, indent=1))
    return 0 if not violations else 1

if __name__ == "__main__":
    sys.exit(main())
