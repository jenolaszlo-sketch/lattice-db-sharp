#!/usr/bin/env python3
"""Blob-level sealed-evidence verification for LATTICEDB-STORAGE-ARCH-INV-01.

Companion to tools/verify-sealed-integrity.py. The two checks are deliberately
separate:

  * verify-sealed-integrity.py works on the **working tree** and is
    line-ending aware, because a checkout with core.autocrlf=true rewrites LF to
    CRLF. Use it in a recovered clone.
  * verify-sealed-blobs.py works on **canonical Git blobs** (`git cat-file
    blob`), which are byte-exact and immune to checkout line-ending settings.
    Use it for the authoritative, line-ending-independent check.

What this script proves:

  1. The sealed manifest `machine-readable/evidence-manifest.json` matches the
     canonical blobs of the sealing commit `f589990` exactly, for every one of
     the 49 immutable files. (The 2 execution ledgers are append-only by design
     and are checked separately.)
  2. Those 49 immutable blobs are **unchanged** between `f589990` and the
     current HEAD: consolidation and the owner-decision transition rewrote no
     historical content.
  3. The 2 live ledgers at HEAD are **insertion-only** relative to their sealed
     blobs at `f589990`: every sealed line survives unmodified and in order; only
     insertions are permitted (objective 5).
  4. The sealing commit and its tree identity are as recorded.

Exit code 0 = PASS, 1 = FAIL (including any tamper signal).
"""

from __future__ import annotations

import difflib
import hashlib
import json
import pathlib
import subprocess
import sys

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")

SEALED_COMMIT = "f589990003488a8c98962e1d362c67f994245291"
SEALED_TREE = "d0e8733a479c184f236700f86f5ec91371f96711"
SEALED_MANIFEST = "machine-readable/evidence-manifest.json"
LIVE_LEDGERS = ("LEDGER.md", "machine-readable/ledger.jsonl")


def git_blob(rev: str, path: str) -> bytes | None:
    proc = subprocess.run(
        ["git", "cat-file", "blob", f"{rev}:{path}"], capture_output=True
    )
    if proc.returncode != 0:
        return None
    return proc.stdout


def git_revparse(expr: str) -> str:
    proc = subprocess.run(["git", "rev-parse", expr], capture_output=True, text=True)
    if proc.returncode != 0:
        return ""
    return proc.stdout.strip()


def sha256(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def insertion_only(sealed: bytes, current: bytes) -> tuple[bool, int, int]:
    """True when `current` differs from `sealed` by insertions only."""
    a = sealed.decode("utf-8", "replace").splitlines()
    b = current.decode("utf-8", "replace").splitlines()
    matcher = difflib.SequenceMatcher(a=a, b=b, autojunk=False)
    inserted = 0
    for tag, i1, i2, j1, j2 in matcher.get_opcodes():
        if tag == "equal":
            continue
        if tag == "insert":
            inserted += j2 - j1
            continue
        return False, i1 + 1, i2
    return True, inserted, 0


def main() -> int:
    root = pathlib.Path(__file__).resolve().parent.parent
    manifest_path = root / SEALED_MANIFEST
    if not manifest_path.is_file():
        print(f"FATAL: {SEALED_MANIFEST} not found", file=sys.stderr)
        return 1
    manifest = json.loads(manifest_path.read_text(encoding="utf-8-sig"))
    entries = manifest["files"]

    failures: list[str] = []
    print(f"commission : {manifest.get('commission')}")
    print(f"sealed     : {SEALED_COMMIT}")
    print(f"manifest   : {SEALED_MANIFEST} ({len(entries)} files, blob-level)")
    print()

    # 4. sealing identity
    head = git_revparse("HEAD")
    sealed_tree_actual = git_revparse(f"{SEALED_COMMIT}^{{tree}}")
    print(f"HEAD       : {head}")
    print(f"sealed tree: recorded {SEALED_TREE}")
    print(f"sealed tree: actual   {sealed_tree_actual}")
    if sealed_tree_actual != SEALED_TREE:
        failures.append(
            f"sealed tree mismatch: recorded {SEALED_TREE}, actual {sealed_tree_actual}"
        )
    print()

    # 1 + 2. immutable files: manifest digest vs sealed blob, and sealed blob vs HEAD blob
    #
    # The sealed manifest was generated over the *working tree*. For the 33 files
    # authored as LF-native text, the working-tree bytes equal the canonical blob
    # bytes. For the 16 inherited Windows text files, the working tree held CRLF
    # while git stores the LF-normalized blob, so the manifest digest equals the
    # CRLF-checkout form of the blob. Both forms are canonical Git-preserved
    # content; the check accepts exactly one of the two per file and records which.
    immutable = [e for e in entries if e["path"] not in LIVE_LEDGERS]
    manifest_ok = 0
    unchanged_ok = 0
    forms: dict[str, int] = {"raw blob": 0, "crlf form of blob": 0}
    for entry in immutable:
        path = entry["path"]
        sealed_blob = git_blob(SEALED_COMMIT, path)
        if sealed_blob is None:
            failures.append(f"MISSING sealed blob {path}")
            continue
        raw = sha256(sealed_blob)
        form = "raw blob" if raw == entry["sha256"] else None
        if form is None and b"\x00" not in sealed_blob:
            # text file: the CRLF checkout form of the LF-normalized blob
            crlf = sha256(sealed_blob.replace(b"\n", b"\r\n"))
            if crlf == entry["sha256"]:
                form = "crlf form of blob"
        if form is None:
            failures.append(
                f"MANIFEST-MISMATCH {path}: manifest {entry['sha256'][:16]} matches "
                f"neither the raw blob {raw[:16]} nor its CRLF form"
            )
        else:
            manifest_ok += 1
            forms[form] += 1
        head_blob = git_blob("HEAD", path)
        if head_blob is None:
            failures.append(f"MISSING HEAD blob {path}")
        elif sha256(head_blob) == raw:
            unchanged_ok += 1
        else:
            failures.append(
                f"REWRITTEN {path}: sealed blob {raw[:16]} != HEAD blob {sha256(head_blob)[:16]}"
            )
    print(
        f"IMMUTABLE BLOBS: {len(immutable)} files - {manifest_ok} match the sealed "
        f"manifest digest against the f589990 blob "
        f"({forms['raw blob']} raw blob, {forms['crlf form of blob']} CRLF form of the "
        f"LF blob; the manifest was taken over the working tree), "
        f"{unchanged_ok} byte-identical between f589990 and HEAD"
    )
    print()

    # 3. live ledgers: insertion-only relative to the sealed blob
    print("LIVE LEDGERS at HEAD vs sealed blob at f589990 (insertion-only):")
    for path in LIVE_LEDGERS:
        sealed_blob = git_blob(SEALED_COMMIT, path)
        head_blob = git_blob("HEAD", path)
        if sealed_blob is None or head_blob is None:
            failures.append(f"{path}: cannot read blobs")
            print(f"  {path}: FATAL cannot read blobs")
            continue
        ok, detail, _ = insertion_only(sealed_blob, head_blob)
        if ok:
            print(
                f"  {path}: insertion-only OK - {detail} line(s) inserted, "
                f"0 removed/modified"
            )
        else:
            failures.append(f"{path}: sealed line {detail} was removed or rewritten")
            print(f"  {path}: VIOLATION at sealed line {detail}")
    print()

    if failures:
        print("RESULT: FAIL")
        for failure in failures:
            print(f"  - {failure}")
        return 1
    print(
        "RESULT: PASS - every sealed manifest digest is explained by the canonical "
        "f589990 blob (raw, or its CRLF checkout form where the manifest was taken "
        "over a CRLF working tree); all immutable blobs are byte-identical between "
        "f589990 and HEAD, so no historical content was rewritten; the live ledgers "
        "were extended by insertions only."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
