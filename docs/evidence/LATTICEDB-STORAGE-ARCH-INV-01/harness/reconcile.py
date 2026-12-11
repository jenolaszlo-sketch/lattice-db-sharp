"""Verify immutable inputs with read-only Git operations and hash package members."""
import hashlib
import json
import os
import platform
import subprocess
import sys
import zipfile
from pathlib import Path
from xml.etree import ElementTree

ROOT = Path(__file__).resolve().parents[1]
SOLO = ROOT.parent
ENTRY = SOLO / ".tmp/latticedb-refresh-entry-01-20261126"
WRAP = ENTRY / "wrapper"
AND = SOLO / "andirit-wp-s64-entry-01"
NATIVE = ENTRY / "upstream"
STRICT = Path("D:/temp/latticedbsharp-recovery-01/candidate")
ALT = SOLO / "latticedbsharp-refresh-recovery-alt-design-01"
STRAT = SOLO / "latticedbsharp-refresh-strategic-checkpoint-01-internal-20261127"

def sha(data):
    return hashlib.sha256(data).hexdigest()

def git(repo, *args):
    return subprocess.check_output(["git", "-C", str(repo), *args], env={**os.environ,"GIT_OPTIONAL_LOCKS":"0"})

def rev(repo, spec):
    return git(repo,"rev-parse",spec).decode().strip()

def sums(folder):
    raw = (folder/"SHA256SUMS").read_bytes()
    rows = {}
    for line in raw.decode("utf-8-sig").splitlines():
        digest, name = line.split(maxsplit=1)
        name = name.lstrip("*")
        assert name not in rows
        assert sha((folder/name).read_bytes()) == digest.lower(), (folder,name)
        rows[name] = digest
    return dict(manifest=sha(raw),count=len(rows))

def andirit(commit, suffix, manifest, expected):
    prefix = "docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-" + suffix + "-evidence/"
    raw = git(AND,"show",commit+":"+prefix+manifest)
    assert sha(raw) == expected
    obj = json.loads(raw)
    parent = rev(AND,commit+"^")
    assert parent == obj["payload"]["commit"]
    assert rev(AND,parent+"^{tree}") == obj["payload"]["tree"]
    assert git(AND,"diff","--name-only",parent,commit).decode().strip() == prefix+manifest
    leaves = {x.split(None,3)[3]:x.split(None,3)[2] for x in git(AND,"ls-tree","-r",parent).decode().splitlines()}
    ids = []
    for entry in obj["entries"]:
        assert leaves[entry["path"]] == entry["git_blob"]
        ids.append(entry["git_blob"])
    batch = subprocess.run(["git","-C",str(AND),"cat-file","--batch"],input=("\n".join(ids)+"\n").encode(),capture_output=True,check=True).stdout
    offset = 0
    for entry in obj["entries"]:
        eol = batch.index(b"\n",offset)
        oid, kind, size = batch[offset:eol].decode().split()
        size = int(size)
        raw = batch[eol+1:eol+1+size]
        offset = eol+2+size
        assert (oid,kind,size,sha(raw)) == (entry["git_blob"],"blob",entry["bytes"],entry["sha256"])
    return dict(seal=commit,tree=rev(AND,commit+"^{tree}"),payload=obj["payload"],manifest=expected,count=len(ids))

def package(path):
    with zipfile.ZipFile(path) as z:
        names = z.namelist()
        spec = ElementTree.fromstring(z.read(next(n for n in names if n.endswith(".nuspec"))))
        commit = spec.find(".//{*}repository").get("commit")
        prefix = "build/LatticeDbSharp/"
        members = {n:dict(bytes=len(z.read(n)),sha256=sha(z.read(n))) for n in names if n.startswith(("lib/","runtimes/",prefix))}
        if prefix+"upstream.json" not in names:
            return dict(archive=str(path),sha256=sha(path.read_bytes()),commit=commit,tree=rev(WRAP,commit+"^{tree}"),members=members,identity=json.loads(z.read(prefix+"identity.json")))
        pin = json.loads(z.read(prefix+"upstream.json"))
        assets = {}
        for n in names:
            if n.endswith("/asset.json"):
                a = json.loads(z.read(n))
                rid = a["runtimeIdentifier"]
                native = members["runtimes/"+rid+"/native/"+a["fileName"]]
                assert native["sha256"] == a["sha256"] and native["bytes"] == a["length"]
                assets[rid] = dict(native=native,source=a.get("patchSet"),exports=a.get("verifiedExportCount"),abi=members[n.replace("asset.json","abi.json")])
        pin_commit = pin["commit"]
        assert sha(git(NATIVE,"show",pin_commit+":include/lattice.h")) == pin["header"]["sha256"]
        return dict(archive=str(path),sha256=sha(path.read_bytes()),commit=commit,tree=rev(WRAP,commit+"^{tree}"),native_pin=pin,members=members,assets=assets)

def main():
    records = {}
    for d in (ALT,STRAT,SOLO/"latticedbsharp-bolt-release-gates-01-owner-acceptance-01",SOLO/"latticedbsharp-bolt-release-gates-01-qual-01"):
        records[d.name] = sums(d)
    result = dict(manifests=records)
    result["andirit"] = [andirit("60c47dfcebb8219a3efdbe0e6411847fa2cf87c1","DELTA-INV-01","evidence-manifest.sha256","9cb77cf147fc9573a9a5cc411ba24c2997e4f1ce9ff4bdb086919b2cba2cc3fe"),andirit("0afd0fc2c49a876a0d0cb2eedc4bcab71c4d4f6e","QUAL-01-R1","manifest.json","dc2d2ef8b0d083c0b80aa4d001449e3a57114c76961ab8a08874f8c6fbe7cb33")]
    result["alt_archive"]=sha(ALT.with_suffix(".zip").read_bytes())
    assert result["alt_archive"]=="71a7c152bc6ccb35e5a4670acfef7be40d0c2b16551b0f7f53bbf46fe5d15df1"
    historical = json.loads((ALT/"evidence/input-inventory.json").read_bytes())
    for v in historical["historical_artifacts"]:
        assert sha(git(WRAP,"show",v["revision"]+":"+v["path"])) == v["recorded_sha256"]
    result["historical_blob_digests_verified"] = len(historical["historical_artifacts"])
    trees = {}
    for repo,ids in [(AND,["f8c8a28","f8d03fa","bea32ec"]),(NATIVE,["9800159","ce4d672"]),(STRICT,["855de45"]),(WRAP,["40bc81c","6a07c06","5747c8a","593d84c","d467bd6","42f3eb7","40fc5b4","976975e","49845ee","7b90961"])]:
        for i in ids:
            trees[rev(repo,i)] = rev(repo,i+"^{tree}")
    result["revisions"] = trees
    for i,t in historical["trees"].items():
        assert trees[i] == t
    result["candidate_project_reference"] = [s.strip() for s in git(AND,"show","f8c8a28:src/Andirit.LatticeDb/Andirit.LatticeDb.csproj").decode().splitlines() if 'Include="LatticeDbSharp"' in s]
    paths = [ENTRY/"inputs"/("latticedbsharp."+v+".nupkg") for v in ["0.2.0","0.3.0"]]
    preview = Path("D:/nuget-packages/latticedbsharp/0.3.0-graph-preview.1/latticedbsharp.0.3.0-graph-preview.1.nupkg")
    result["packages"] = {p.name:package(p) for p in paths+[preview]}
    result["environment"] = dict(os=platform.platform(),python=sys.version,git=git(AND,"version").decode().strip())
    out = ROOT/"machine-readable/baseline.json"
    out.parent.mkdir(exist_ok=True)
    out.write_text(json.dumps(result,indent=2)+"\n",encoding="utf-8")
    print(json.dumps({k:v for k,v in result.items() if k not in ("packages","revisions")},indent=2))

if __name__=="__main__":
    main()
