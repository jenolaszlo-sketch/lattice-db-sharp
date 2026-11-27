"""Independent minimal reproduction: published LatticeDbSharp 0.3.0 patched
LatticeDB v0.15.0 Windows x64 DLL, final-frame truncation after acknowledgment.

Uses only the already-published qualification harness functions for fixture
creation/mutation/observation. Fixtures are created fresh by this script.
"""
import hashlib
import json
import os
import shutil
import sys
from pathlib import Path

QUAL = Path(os.environ.get("LATTICE_QUALIFICATION_HARNESS", ""))
if not QUAL.is_dir():
    raise SystemExit(
        "Set LATTICE_QUALIFICATION_HARNESS to the directory containing "
        "qualification_campaign.py."
    )
sys.path.insert(0, str(QUAL))
import qualification_campaign as qc  # noqa: E402


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def main():
    subject = Path(sys.argv[1]).resolve()
    label = sys.argv[2]
    root = Path(sys.argv[3]).resolve()
    if root.exists():
        shutil.rmtree(root)
    root.mkdir(parents=True)

    identity = {"bytes": subject.stat().st_size, "sha256": sha(subject)}
    base = root / "fixture.ltdb"
    receipt = qc.crash_fixture(qc.HERE, subject, base, 3, False, False)
    raw = Path(str(base) + "-wal").read_bytes()
    info = qc.parse(raw)

    results = []
    for case in ("clean", "truncate-final-half", "remove-final",
                 "truncate-at-boundary", "header-undercount"):
        for mode in ("read-write", "read-only"):
            target = root / f"{case}-{mode}.ltdb"
            qc.copy_family(base, target)
            Path(str(target) + "-wal").write_bytes(qc.mutate(raw, info, case))
            before = qc.family(target)
            observed = qc.observe_isolated(qc.HERE, subject, target, mode, False)
            after = qc.family(target)
            results.append({
                "case": case,
                "mode": mode,
                "receipt_acknowledged": receipt["acknowledged"],
                "observed": observed,
                "input_family": before,
                "output_family": after,
                "byte_preserved": before == after,
            })

    print(json.dumps({
        "label": label,
        "subject": str(subject),
        "identity": identity,
        "fixture_wal": info,
        "receipt": receipt,
        "results": results,
    }, indent=2))


if __name__ == "__main__":
    main()
