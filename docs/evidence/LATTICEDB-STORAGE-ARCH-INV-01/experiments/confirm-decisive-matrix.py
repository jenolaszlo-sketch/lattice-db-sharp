"""E-NEW-A: bounded confirmation of the decisive durability matrix.

Scope (fixed before execution, see LEDGER.md L-008):
  shapes : single, multi
  cases  : intact, half, frame, count, absent, checksum
  modes  : ro, rw

Budget (hard):
  600 s wall clock for the whole experiment, 60 s per trial with a process-tree
  kill on expiry. Strictly sequential. Every fixture is a disposable copy under
  the scratch root; the scratch root is removed at the end unless --keep is given.

The published DLLs are opened read-only and are never used as a fixture path.
No canonical repository, protected original or real user database is touched.

Reuses the prior campaign's worker protocol, damage semantics and family hashing
from harness/campaign.py; no prior mutation, oracle or campaign logic is reimplemented.
"""
import argparse
import hashlib
import json
import os
import shutil
import subprocess
import sys
import time
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "harness"))

import campaign  # worker protocol, damage semantics, family hashing  # noqa: E402

WALL_BUDGET_SECONDS = 600
TRIAL_TIMEOUT_SECONDS = 60
SHAPES = ("single", "multi")
CASES = ("intact", "half", "frame", "count", "absent", "checksum")
MODES = ("ro", "rw")


def digest(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def kill_tree(proc):
    """Kill a timed-out trial and every child it started."""
    try:
        subprocess.run(
            ["taskkill", "/PID", str(proc.pid), "/T", "/F"],
            capture_output=True, text=True, timeout=30,
        )
    except Exception:
        pass
    try:
        proc.kill()
    except Exception:
        pass


def observe(dll, folder, mode, timeout=TRIAL_TIMEOUT_SECONDS):
    """Run one trial in a fresh process; kill the process tree on timeout."""
    argv = campaign.argv(dll, folder, mode)
    started = time.monotonic()
    try:
        proc = subprocess.Popen(
            argv, stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True,
        )
    except Exception as exc:  # pragma: no cover - launch failure
        return {"error": f"launch failed: {exc}"}, time.monotonic() - started
    try:
        out, err = proc.communicate(timeout=timeout)
    except subprocess.TimeoutExpired:
        kill_tree(proc)
        try:
            out, err = proc.communicate(timeout=15)
        except Exception:
            out, err = "", ""
        return ({"timeout": True, "seconds": round(time.monotonic() - started, 3),
                 "stderr": err[:500]},
                time.monotonic() - started)
    elapsed = time.monotonic() - started
    if proc.returncode != 0:
        return ({"exit": proc.returncode, "stderr": err[:500]}, elapsed)
    try:
        return json.loads(out), elapsed
    except Exception:
        return {"unparsable": out[:500]}, elapsed


def seed_shape(dll, base, shape):
    """Create a family with the acknowledged receipts recorded by the oracle."""
    base.mkdir(parents=True)
    seed = observe(dll, base, "create")
    if seed[0].get("ack") != [10]:
        raise RuntimeError(f"seed failed for {shape}: {seed[0]}")
    receipts = [10]
    proc = subprocess.Popen(
        campaign.argv(dll, base, "hold", shape),
        stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True,
    )
    try:
        while True:
            line = proc.stdout.readline()
            if not line:
                raise RuntimeError(f"writer failed for {shape}: {proc.stderr.read()}")
            event = json.loads(line)
            if "commit" in event:
                receipts.append(event["commit"])
            elif event.get("ready"):
                break
            else:
                raise RuntimeError(f"unexpected event: {event}")
    finally:
        kill_tree(proc)
        try:
            proc.communicate(timeout=15)
        except Exception:
            pass
    if receipts != campaign.ORACLE[shape]:
        raise RuntimeError(f"receipt mismatch for {shape}: {receipts}")
    return receipts


def run_artifact(dll, label, work, budget_deadline):
    dll = Path(dll).resolve()
    result = {
        "label": label,
        "library": str(dll),
        "library_sha256": digest(dll),
        "library_bytes": dll.stat().st_size,
        "trials": [],
    }
    for shape in SHAPES:
        base = work / f"{label}-{shape}-base"
        receipts = seed_shape(dll, base, shape)
        result.setdefault("receipts", {})[shape] = receipts
        for case in CASES:
            damaged = work / f"{label}-{shape}-{case}-damaged"
            shutil.copytree(base, damaged)
            campaign.alter(damaged, case)
            for mode in MODES:
                if time.monotonic() > budget_deadline:
                    result["stopped"] = "wall-clock budget exhausted"
                    return result
                trial = work / f"{label}-{shape}-{case}-{mode}"
                shutil.copytree(damaged, trial)
                before = campaign.family(trial)
                observed, seconds = observe(dll, trial, mode)
                after = campaign.family(trial)
                rows = observed.get("rows")
                result["trials"].append({
                    "shape": shape,
                    "case": case,
                    "mode": mode,
                    "expected": receipts,
                    "observed": observed,
                    "observed_rows": rows,
                    "matches_acknowledged": rows == receipts,
                    "family_unchanged": before == after,
                    "seconds": round(seconds, 3),
                })
    return result


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--artifact", action="append", required=True,
                        metavar="LABEL=PATH",
                        help="LABEL=path-to-lattice.dll (repeatable)")
    parser.add_argument("--output", required=True, type=Path)
    parser.add_argument("--scratch", type=Path,
                        default=Path(r"C:\Windows\Temp\opencode\storage-arch-01"))
    parser.add_argument("--keep", action="store_true",
                        help="keep the disposable scratch tree for inspection")
    args = parser.parse_args()

    started = time.monotonic()
    deadline = started + WALL_BUDGET_SECONDS
    args.scratch.mkdir(parents=True, exist_ok=True)
    work = args.scratch / f"e-new-a-{int(started)}"
    work.mkdir(parents=True, exist_ok=True)

    report = {
        "experiment": "E-NEW-A",
        "commission": "LATTICEDB-STORAGE-ARCH-INV-01",
        "started_utc": time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime(started)),
        "budget": {
            "wall_clock_seconds": WALL_BUDGET_SECONDS,
            "trial_timeout_seconds": TRIAL_TIMEOUT_SECONDS,
            "sequential": True,
            "scratch_root": str(args.scratch),
        },
        "shapes": list(SHAPES),
        "cases": list(CASES),
        "modes": list(MODES),
        "artifacts": [],
    }
    try:
        for spec in args.artifact:
            label, _, path = spec.partition("=")
            report["artifacts"].append(
                run_artifact(path, label, work, deadline))
    finally:
        report["finished_utc"] = time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime())
        report["elapsed_seconds"] = round(time.monotonic() - started, 2)
        report["scratch_retained"] = str(work) if args.keep else None
        args.output.parent.mkdir(parents=True, exist_ok=True)
        args.output.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
        if not args.keep:
            shutil.rmtree(work, ignore_errors=True)

    lines = []
    for art in report["artifacts"]:
        lines.append(f"== {art['label']} {art['library_sha256'][:16]} "
                     f"{art['library_bytes']}B")
        for t in art["trials"]:
            lines.append(
                f"{t['shape']:6} {t['case']:8} {t['mode']:3} "
                f"expected={t['expected']} observed_rows={t['observed_rows']} "
                f"open={t['observed'].get('open')} "
                f"unchanged={t['family_unchanged']} "
                f"match={t['matches_acknowledged']} {t['seconds']}s")
    transcript = "\n".join(lines) + "\n"
    args.output.with_suffix(".txt").write_text(transcript, encoding="utf-8")
    print(transcript)
    print(f"elapsed {report['elapsed_seconds']}s -> {args.output}")


if __name__ == "__main__":
    main()
