"""Read NuGet payloads and reconcile the C headers, imports and Windows DLLs."""

import argparse
import ctypes
import hashlib
import json
from pathlib import Path
import re
import xml.etree.ElementTree as et
import zipfile


def sha(data):
    return hashlib.sha256(data).hexdigest()


def c_functions(header):
    source = re.sub(r"/\*.*?\*/|//[^\n]*", "", header.read_text(encoding="utf-8"), flags=re.S)
    pattern = r"^([\w ]+\*?\s*)(lattice_\w+)\s*\(([^;{}]*)\)\s*;"
    return {
        name: re.sub(r"\s+", " ", f"{result.strip()} {name}({parameters.strip()})").replace("( ", "(")
        for result, name, parameters in re.findall(pattern, source, re.M)
    }


def package(path):
    with zipfile.ZipFile(path) as archive:
        entries = archive.namelist()
        spec = et.fromstring(archive.read(next(name for name in entries if name.endswith(".nuspec"))))
        metadata = spec.find("{*}metadata")
        repo = metadata.find("{*}repository")
        manifests = {}
        assets = {}
        for name in entries:
            if name.startswith("runtimes/") and "/native/" in name:
                _, rid, _, file = name.split("/")
                data = archive.read(name)
                assets[rid] = {"file": file, "bytes": len(data), "sha256": sha(data)}
            if name.endswith("/asset.json"):
                native = json.loads(archive.read(name))
                manifests[native["runtimeIdentifier"]] = native
        for rid, details in assets.items():
            native = manifests.get(rid)
            if native:
                assert details["sha256"] == native["sha256"] and details["bytes"] == native["length"]
                for key in ("upstreamVersion", "upstreamCommit", "zigVersion", "sourceMode", "verifiedExportCount"):
                    if key in native:
                        details[key] = native[key]
                details["effectiveSourceSha256"] = native.get("patchSet", {}).get("effectiveSourceSha256")
        return {
            "version": metadata.findtext("{*}version"),
            "source_revision": repo.get("commit") if repo is not None else None,
            "package_sha256": sha(path.read_bytes()),
            "managed_dll": {name: sha(archive.read(name)) for name in entries if name.startswith("lib/") and name.endswith(".dll")},
            "signature_present": ".signature.p7s" in entries,
            "native_assets": assets,
        }


def coverage(wrapper, base, target, current_dll, target_dll, destination):
    source = wrapper / "src/LatticeDbSharp"
    declarations = (source / "Interop/NativeMethods.cs").read_text(encoding="utf-8")
    imports = dict(re.findall(r'EntryPoint = "(\w+)"[^\]]*\]\s*internal static (?:unsafe )?partial\s+[\w<>]+\s+(\w+)\(', declarations))
    assert len(imports) == declarations.count("EntryPoint = ")
    texts = [(path.relative_to(source).as_posix(), path.read_text(encoding="utf-8").splitlines())
             for path in source.rglob("*.cs") if "obj" not in path.parts and path.name != "NativeMethods.cs"]
    a, b = c_functions(base), c_functions(target)
    assert set(imports) <= a.keys()
    native = [ctypes.CDLL(str(dll.resolve())) for dll in (current_dll, target_dll)]
    rows = []
    for name in sorted(a.keys() | b.keys()):
        interop = imports.get(name, "")
        locations = [
            f"{path}:{index}" for path, lines in texts for index, line in enumerate(lines, 1)
            if interop and re.search(r"\bNativeMethods\." + interop + r"\b", line)
        ]
        if name not in b:
            exposure = "Deprecated or removed"
        elif name.startswith("lattice_embedding_client_"):
            exposure = "Intentionally excluded"
        elif "deserialize_borrowed" in name or name == "lattice_stream_read":
            exposure = "Requires redesign"
        elif not interop:
            exposure = "Not exposed"
        elif name in {
            "lattice_error_message", "lattice_close", "lattice_open_v4", "lattice_deserialize",
            "lattice_node_delete", "lattice_node_get_labels", "lattice_node_add_label",
            "lattice_node_create", "lattice_node_remove_label", "lattice_node_set_property",
            "lattice_node_set_vector", "lattice_edge_set_property", "lattice_batch_insert",
            "lattice_query_bind", "lattice_result_get",
        }:
            exposure = "Partially exposed"
        else:
            exposure = "Fully exposed"
        baseline, candidate = (hasattr(dll, name) for dll in native)
        assert not interop or (baseline and candidate)
        delta = "Added" if name not in a else "Removed" if name not in b else "Same declaration" if a[name] == b[name] else "Declaration differs"
        rows.append([name, a.get(name, ""), b.get(name, ""), delta,
                     "yes" if baseline else "no", "yes" if candidate else "no",
                     interop, ", ".join(locations), exposure])
    import csv
    with destination.open("w", encoding="utf-8", newline="") as file:
        writer = csv.writer(file, lineterminator="\n")
        writer.writerow(["symbol", "0.15.0 C declaration", "0.18.1 C declaration", "declaration delta",
                         "0.15.0 NuGet Windows export", "0.18.1 upstream Windows export",
                         "managed import", "managed call sites relative to src/LatticeDbSharp", "exposure"])
        writer.writerows(rows)
    return {"baseline_declarations": len(a), "target_declarations": len(b),
            "imports": len(imports), "added": sorted(b.keys() - a.keys()),
            "removed": sorted(a.keys() - b.keys()),
            "changed_declarations": sorted(name for name in a.keys() & b.keys() if a[name] != b[name]),
            "baseline_missing_dll_exports": [row[0] for row in rows if row[1] and row[4] == "no"],
            "target_missing_dll_exports": [row[0] for row in rows if row[2] and row[5] == "no"],
            "unused_imports": [row[0] for row in rows if row[6] and not row[7]]}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("wrapper", type=Path)
    parser.add_argument("base_header", type=Path)
    parser.add_argument("target_header", type=Path)
    parser.add_argument("inputs", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    evidence = args.inputs
    old_dll = evidence / "package-030/runtimes/win-x64/native/lattice.dll"
    new_dll = evidence / "target-win/latticedb-0.18.1/lib/lattice.dll"
    result = {
        "packages": [package(path) for path in sorted(evidence.glob("latticedbsharp.*.nupkg"))],
        "coverage": coverage(args.wrapper, args.base_header, args.target_header, old_dll, new_dll,
                             args.output / "api-coverage.csv"),
        "target_windows_dll_sha256": sha(new_dll.read_bytes()),
    }
    print(json.dumps(result, indent=2))
