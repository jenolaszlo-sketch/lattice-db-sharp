"""Independent case reproduction against an exact subject DLL.

Creates a fresh fixture with the supplied producer DLL, then applies one
disposable-copy mutation per case and observes the subject DLL in a separate
process. Captures native process exits (crashes) explicitly.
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
    producer = Path(sys.argv[3]).resolve()
    root = Path(sys.argv[4]).resolve()
    cases = sys.argv[5].split(",")
    if root.exists():
        shutil.rmtree(root)
    root.mkdir(parents=True)

    identity = {
        "subject": {"bytes": subject.stat().st_size, "sha256": sha(subject)},
        "producer": {"bytes": producer.stat().st_size, "sha256": sha(producer)},
    }
    base = root / "fixture.ltdb"
    receipt = qc.crash_fixture(qc.HERE, producer, base, 3, False, False)
    raw = Path(str(base) + "-wal").read_bytes()
    info = qc.parse(raw)

    results = []
    for case in cases:
        target = root / f"{case}.ltdb"
        qc.copy_family(base, target)
        Path(str(target) + "-wal").write_bytes(qc.mutate(raw, info, case))
        before = qc.family(target)
        observed = qc.observe_isolated(qc.HERE, subject, target, "read-write", False)
        after = qc.family(target)
        results.append({
            "case": case,
            "receipt_acknowledged": receipt["acknowledged"],
            "observed": observed,
            "input_family": before,
            "output_family": after,
            "byte_preserved": before == after,
        })

    print(json.dumps({
        "label": label,
        "identity": identity,
        "fixture_wal": info,
        "receipt": receipt,
        "results": results,
    }, indent=2))


if __name__ == "__main__":
    main()
