#!/usr/bin/env python3
"""Sealed-evidence integrity check for LATTICEDB-STORAGE-ARCH-INV-01.

The sealed manifest `machine-readable/evidence-manifest.json` records the SHA-256
of every file as it stood at the sealing commit `f589990`. Two of those files are
the execution ledgers, which are **append-only by design**: the owner-decision
transition added entries to them after sealing. A naive "does every hash still
match?" check therefore reports a false tamper alarm on exactly those two files.

This script checks the property that actually matters:

  * for every **immutable** sealed file, the current bytes must hash exactly to
    the sealed digest;
  * for each **live ledger**, the sealed content must survive as an unmodified,
    in-order subsequence: only *insertions* are permitted, never a deletion or a
    modification of a sealed line;
  * the two ledgers must together contain the sealed entries L-001..L-011 intact
    and the transition entries L-012..L-016 in order.

Exit code 0 means the evidence is intact; 1 means a violation was found.

Requires the full git history (the transfer bundle carries it) so that the sealed
blobs can be read directly with `git show`.
"""

from __future__ import annotations

import difflib
import hashlib
import json
import pathlib
import re
import subprocess
import sys

# Windows consoles may not be UTF-8; keep the report ASCII-safe so a recovering
# party on a default code page can read it without mojibake.
if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")

SEALED_COMMIT = "f589990003488a8c98962e1d362c67f994245291"
SEALED_MANIFEST = "machine-readable/evidence-manifest.json"
POST_MANIFEST = "machine-readable/evidence-manifest-2.json"

# The two files that are append-only by design after sealing.
LIVE_LEDGERS = ("LEDGER.md", "machine-readable/ledger.jsonl")


def git_show(rev: str, path: str) -> bytes | None:
    proc = subprocess.run(
        ["git", "show", f"{rev}:{path}"], capture_output=True
    )
    if proc.returncode != 0:
        return None
    return proc.stdout


def normalize(data: bytes) -> bytes:
    """Canonical (repository) form: LF line endings, as stored in the git blob.

    The sealed digests were taken over the canonical form, so a recovering party
    whose checkout applies CRLF (git's `core.autocrlf=true`, the default on this
    host) must still verify clean. Content equality is therefore decided on the
    canonical form; the raw-byte digest is reported alongside it.
    """
    return data.replace(b"\r\n", b"\n")


def digest_matches(sealed_sha: str, data: bytes) -> tuple[bool, bool, str]:
    """Return (match, raw_match, raw_digest) for the given file bytes.

    `match` is true when the bytes are byte-identical to the sealed file
    (`raw_match`) or differ only in line endings.
    """
    raw_digest = hashlib.sha256(data).hexdigest()
    if raw_digest == sealed_sha:
        return True, True, raw_digest
    if hashlib.sha256(normalize(data)).hexdigest() == sealed_sha:
        return True, False, raw_digest
    return False, False, raw_digest


def check_immutable(root: pathlib.Path, entries: list[dict]) -> tuple[list[str], list[str]]:
    """Return (failures, notes). Notes record line-ending-equivalent files."""
    failures = []
    notes = []
    for entry in entries:
        path = entry["path"]
        if path in LIVE_LEDGERS:
            continue
        target = root / path
        if not target.is_file():
            failures.append(f"MISSING  {path}")
            continue
        match, raw_match, raw_digest = digest_matches(
            entry["sha256"], target.read_bytes()
        )
        if not match:
            failures.append(
                f"MODIFIED {path} expected {entry['sha256'][:16]} got {raw_digest[:16]}"
            )
        elif not raw_match:
            notes.append(path)
    return failures, notes


def check_ledger_insertion_only(
    root: pathlib.Path, path: str, sealed: bytes, current: bytes
) -> tuple[list[str], list[str]]:
    """Return (violations, summary). Only insertions are permitted."""
    violations: list[str] = []
    sealed_lines = normalize(sealed).decode("utf-8", "replace").splitlines()
    current_lines = normalize(current).decode("utf-8", "replace").splitlines()
    matcher = difflib.SequenceMatcher(
        a=sealed_lines, b=current_lines, autojunk=False
    )
    inserted = 0
    for tag, i1, i2, j1, j2 in matcher.get_opcodes():
        if tag == "equal":
            continue
        if tag == "insert":
            inserted += j2 - j1
            continue
        removed = i2 - i1
        violations.append(
            f"{path}: sealed lines {i1 + 1}-{i2} are {tag} "
            f"({removed} line(s) removed or rewritten)"
        )
        for offset, line in enumerate(sealed_lines[i1:i2]):
            violations.append(f"    sealed[{i1 + offset + 1}] {line[:100]}")

    summary = (
        f"{path}: {len(sealed_lines)} sealed line(s), "
        f"{len(current_lines)} current line(s), {inserted} line(s) inserted, "
        f"0 removed/modified" if not violations else f"{path}: VIOLATIONS"
    )
    return violations, summary


def main() -> int:
    root = pathlib.Path(__file__).resolve().parent.parent
    manifest_path = root / SEALED_MANIFEST
    if not manifest_path.is_file():
        print(f"FATAL: {SEALED_MANIFEST} not found", file=sys.stderr)
        return 1
    manifest = json.loads(manifest_path.read_text(encoding="utf-8-sig"))
    entries = manifest["files"]

    print(f"commission : {manifest.get('commission')}")
    print(f"sealed     : {SEALED_COMMIT}")
    print(f"manifest   : {SEALED_MANIFEST} ({len(entries)} files)")
    print()

    failures, eol_notes = check_immutable(root, entries)

    immutable_count = len(entries) - len(LIVE_LEDGERS)
    if failures:
        print(f"IMMUTABLE FILES: {len(failures)} violation(s)")
        for failure in failures:
            print(f"  {failure}")
    else:
        exact = immutable_count - len(eol_notes)
        print(
            f"IMMUTABLE FILES: all {immutable_count} match their sealed digest "
            f"({exact} byte-exact, {len(eol_notes)} line-ending-equivalent)"
        )
        if eol_notes:
            print(
                "  note: the line-ending-equivalent files differ only in CRLF/LF "
                "checkout form (core.autocrlf=true); canonical content is identical."
            )
    print()

    print("LIVE LEDGERS (append-only; insertion-only check):")
    for path in LIVE_LEDGERS:
        sealed = git_show(SEALED_COMMIT, path)
        if sealed is None:
            failures.append(f"{path}: cannot read sealed blob from git")
            print(f"  {path}: FATAL cannot read sealed blob")
            continue
        current = (root / path).read_bytes()
        violations, summary = check_ledger_insertion_only(root, path, sealed, current)
        failures.extend(violations)
        print(f"  {summary}")
    print()

    # Ledger entry ordering and completeness.
    #
    # The expectation is derived from the sealed commit rather than hardcoded, so
    # that the check is correct at any point in the ledger's life: the sealed
    # entries must be present and in order, and any later entries must extend the
    # sequence contiguously.
    jsonl = root / "machine-readable/ledger.jsonl"
    ids = []
    malformed = 0
    for line in jsonl.read_text(encoding="utf-8-sig").splitlines():
        if not line.strip():
            continue
        try:
            ids.append(json.loads(line)["id"])
        except Exception:
            malformed += 1

    sealed_ids = []
    sealed_jsonl = git_show(SEALED_COMMIT, "machine-readable/ledger.jsonl")
    if sealed_jsonl is not None:
        for line in normalize(sealed_jsonl).decode("utf-8", "replace").splitlines():
            if line.strip():
                try:
                    sealed_ids.append(json.loads(line)["id"])
                except Exception:
                    pass

    problems = []
    if sealed_ids:
        if ids[: len(sealed_ids)] != sealed_ids:
            problems.append(
                f"ledger.jsonl does not begin with the sealed sequence {sealed_ids[0]}..{sealed_ids[-1]}"
            )
        else:
            extra = ids[len(sealed_ids) :]
            expected_extra = [
                f"L-{n:03d}" for n in range(len(sealed_ids) + 1, len(ids) + 1)
            ]
            if extra != expected_extra:
                problems.append(
                    f"ledger.jsonl post-seal entries are {extra}, expected {expected_extra}"
                )
    if malformed:
        problems.append(f"ledger.jsonl has {malformed} malformed line(s)")

    for problem in problems:
        failures.append(problem)
    print(
        f"LEDGER ORDER: {len(ids)} entries, {ids[0] if ids else '-'}..{ids[-1] if ids else '-'}"
        + (f" (sealed {len(sealed_ids)} + {len(ids) - len(sealed_ids)} appended)" if sealed_ids else "")
        + ("" if not problems else "  [MISMATCH]")
        + (f", {malformed} malformed" if malformed else "")
    )
    print()

    # Cross-twin consistency: the human-readable index in LEDGER.md must agree
    # with the machine-readable twin. Without this, a forged row inserted into the
    # index table would pass the insertion-only rule while contradicting the JSONL.
    index_ids = []
    for line in normalize((root / "LEDGER.md").read_bytes()).decode(
        "utf-8", "replace"
    ).splitlines():
        stripped = line.strip()
        if stripped.startswith("|") and stripped.endswith("|"):
            first = stripped.split("|")[1].strip()
            if re.fullmatch(r"L-\d{3}", first):
                index_ids.append(first)
    index_ids = list(dict.fromkeys(index_ids))
    twin_ids = list(dict.fromkeys(ids))
    # L-000 is the inherited prior-session row in the human-readable index; it was
    # sealed before the machine-readable twin began, so it has no JSONL entry by
    # design. It is verified against the sealed commit instead.
    PRIOR_ONLY = {"L-000"}
    missing_from_index = [i for i in twin_ids if i not in index_ids]
    missing_from_twin = [
        i for i in index_ids if i not in twin_ids and i not in PRIOR_ONLY
    ]
    if missing_from_index:
        failures.append(
            f"LEDGER.md index is missing entries present in ledger.jsonl: {missing_from_index}"
        )
    if missing_from_twin:
        failures.append(
            f"LEDGER.md index contains entries absent from ledger.jsonl: {missing_from_twin}"
        )
    print(
        f"LEDGER TWINS: index lists {len(index_ids)} entr(ies), "
        f"jsonl lists {len(twin_ids)} entr(ies) - "
        + ("consistent" if not (missing_from_index or missing_from_twin) else "INCONSISTENT")
        + (
            f" (index-only prior rows: {sorted(PRIOR_ONLY & set(index_ids))})"
            if PRIOR_ONLY & set(index_ids)
            else ""
        )
    )
    print()

    post = root / POST_MANIFEST
    if post.is_file():
        post_manifest = json.loads(post.read_text(encoding="utf-8-sig"))
        bad = []
        eol_post = []
        for e in post_manifest["files"]:
            if e["path"] in LIVE_LEDGERS or e["path"] == POST_MANIFEST:
                continue
            candidate = root / e["path"]
            if not candidate.is_file():
                continue
            match, raw_match, _ = digest_matches(
                e["sha256"], candidate.read_bytes()
            )
            if not match:
                bad.append(e["path"])
            elif not raw_match:
                eol_post.append(e["path"])
        if bad:
            failures.append(f"post-decision manifest mismatches: {bad}")
        print(
            f"POST-DECISION MANIFEST: {len(post_manifest['files'])} entries, "
            f"{len(bad)} mismatch(es), {len(eol_post)} line-ending-equivalent"
            + (" (live ledgers excluded: append-only by design)" if bad else "")
        )
        print()

    if failures:
        print("RESULT: FAIL")
        for failure in failures:
            print(f"  - {failure}")
        return 1

    print("RESULT: PASS - sealed evidence intact; only insertions in the live ledgers.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
