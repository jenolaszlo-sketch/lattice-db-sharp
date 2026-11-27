"""Reproduce omission of a multi-frame acknowledged transaction on the
published LatticeDbSharp 0.3.0 patched v0.15.0 Windows x64 payload."""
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
    dll = Path(sys.argv[1]).resolve()
    root = Path(sys.argv[2]).resolve()
    if root.exists():
        shutil.rmtree(root)
    root.mkdir(parents=True)

    base = root / "fixture.ltdb"
    receipt = qc.crash_fixture(qc.HERE, dll, base, 4, True, False)
    raw = Path(str(base) + "-wal").read_bytes()
    info = qc.parse(raw)

    results = []
    for case in ("clean", "truncate-final-half", "remove-final", "header-undercount"):
        target = root / f"{case}.ltdb"
        qc.copy_family(base, target)
        Path(str(target) + "-wal").write_bytes(qc.mutate(raw, info, case))
        before = qc.family(target)
        observed = qc.observe_isolated(qc.HERE, dll, target, "read-write", False)
        after = qc.family(target)
        results.append({
            "case": case,
            "observed": observed,
            "input_family": before,
            "output_family": after,
            "byte_preserved": before == after,
        })

    print(json.dumps({
        "subject": {"bytes": dll.stat().st_size, "sha256": sha(dll)},
        "fixture_wal": info,
        "receipt": receipt,
        "results": results,
    }, indent=2))


if __name__ == "__main__":
    main()
