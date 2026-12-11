"""Read immutable Git objects; the only fetch destination is a disposable bare repository."""
from pathlib import Path
import hashlib
import json
import re
import subprocess
import sys

ROOT = Path(__file__).resolve().parent
SOURCES = {"ARCH-INV-01":"71c9104","CONTRACT-01":"9e0c4d8","CONTRACT-QUAL-01":"9b6cc35","CONTRACT-REFINE-01":"c7fa5b0","CONTRACT-REFINE-REM-01":"d62755b"}
PROTECTED = [ROOT.parent.parent / "LatticeDBSharp", ROOT.parent.parent / "LatticeDBSharp-recovery-01", Path("D:/temp/latticedbsharp-recovery-01/upstream")]

def save(path, data):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n", encoding="utf-8", newline="\n")

def call(*args, cwd=None):
    return subprocess.check_output(args, cwd=cwd)

def git(path, *args):
    return call("git","--no-optional-locks","-C",path,*args)

def sha(b):
    return hashlib.sha256(b).hexdigest()

def snapshot(path):
    status = git(path,"status","--porcelain=v1","-z","--untracked-files=all").decode().split("\0")
    return dict(path=str(path), origin=git(path,"remote","get-url","origin").decode().strip(),
                revision=git(path,"show","-s","--format=%H %T").decode().strip(),status=status[:-1],
                tracked_diff=sha(git(path,"diff","--binary","HEAD")),untracked={
                    s[3:]:sha((path/s[3:]).read_bytes()) for s in status if s.startswith("?? ") and (path/s[3:]).is_file()})

def source(name):
    return ROOT.parent / ("LATTICEDB-STORAGE-"+name)

def admission(scratch, out):
    entries = {}
    for key, prefix in SOURCES.items():
        local = source(key)
        name = local.name.lower()+"-evidence"
        remote = "<owner-handle>-sketch/"+name
        url = "https://github.com/"+remote+".git"
        info = json.loads(call("gh","api","repos/"+remote,"--jq","{id,node_id,full_name,private,default_branch}"))
        assert info["private"] and info["full_name"] == remote
        dest = scratch / "remote" / name
        dest.parent.mkdir(parents=True, exist_ok=True)
        if not dest.exists():
            call("git","clone","--bare",url,dest)
        local_id = git(local,"rev-parse","HEAD").decode().strip()
        head = git(dest,"rev-parse","refs/heads/main").decode().strip()
        assert local_id == head and head.startswith(prefix)
        files = git(dest,"ls-tree","-r","--name-only",head).decode().splitlines()
        def blob(p):
            return git(dest,"show",head+":"+p)
        item = dict(github=info, refs=git(local,"ls-remote",url).decode().splitlines(),commit=head,tree=git(dest,"rev-parse",head+"^{tree}").decode().strip(),
                    canonical=snapshot(local),fsck_local=git(local,"fsck","--full").decode(),fsck_remote=git(dest,"fsck","--full").decode(),files=files,manifests={})
        for m in [p for p in files if "evidence-manifest" in p and p.endswith(".json")]:
            manifest = json.loads(blob(m).decode("utf-8-sig"))
            checks = []
            for row in manifest["files"]:
                p = row["path"].replace("\\","/")
                b = blob(p) if p in files else None
                raw = (local/p).read_bytes() if (local/p).is_file() else None
                def matches(v):
                    return v is not None and sha(v).lower()==row["sha256"].lower() and len(v)==row["bytes"]
                checks.append(dict(path=p,declared=row["sha256"],blob=matches(b),checkout=matches(raw),crlf=matches(b.replace(b"\r\n",b"\n").replace(b"\n",b"\r\n")) if b else False))
            item["manifests"][m] = dict(declared=manifest["file_count"],entries=checks)
        if key.endswith("REM-01"):
            parent = git(dest,"rev-parse","HEAD^").decode().strip()
            assert parent.startswith("d8a8a7a")
            item.update(parent=parent,parent_tree=git(dest,"rev-parse","HEAD^^{tree}").decode().strip(),
                        parent_diff=git(dest,"diff","--name-status",parent,head).decode().splitlines(),
                        ledger_md=re.findall(r"^### (L-\d+) .*?$",blob("LEDGER.md").decode().replace("\r",""),re.M),
                        ledger_json=[j["id"] for j in map(json.loads,blob("machine-readable/ledger.jsonl").splitlines())])
        entries[key]=item
    save(out/"admission.json",entries)
    save(out/"protected-before.json",[snapshot(p) for p in PROTECTED])
    return entries

def regressions(scratch,out,entries):
    runs={}
    for key,version in [("CONTRACT-QUAL-01","HEAD"),("CONTRACT-REFINE-01","HEAD"),("CONTRACT-REFINE-REM-01","HEAD^"),("CONTRACT-REFINE-REM-01","HEAD")]:
        repo=source(key)
        revision=git(repo,"rev-parse",version).decode().strip()
        files=git(repo,"ls-tree","-r","--name-only",revision,"experiments").decode().splitlines()
        path=next(p for p in files if p.endswith(".py"))
        hot=scratch/"scratch"/revision
        hot.mkdir(parents=True,exist_ok=True)
        code=git(repo,"show",revision+":"+path)
        script=hot/Path(path).name
        script.write_bytes(code)
        proc=subprocess.run([sys.executable,"-B",script],cwd=hot,capture_output=True,timeout=40)
        stdout=proc.stdout
        (out/(revision+".stdout")).write_bytes(stdout)
        data=json.loads(stdout.decode("utf-8-sig"))
        receipt=next((p for p in files if p.endswith("results.json")),None)
        original=git(repo,"show",revision+":"+receipt) if receipt else b""
        runs[revision]=dict(source=path,source_sha256=sha(code),git_blob=git(repo,"rev-parse",revision+":"+path).decode().strip(),
                            command=["python","-B",Path(path).name],exit=proc.returncode,stderr=proc.stderr.decode(),
                            candidate_receipt_path=receipt,candidate_receipt_bytes=len(original),
                            matches_archived_json=(data==json.loads(original) if original.strip() else None),overall=data["overall"],
                            groups={k:{f:v.get(f) for f in ("cases","violations","result")} for k,v in data["experiments"].items()})
    save(out/"historical-runs.json",runs)

if __name__=="__main__":
    scratch=Path(sys.argv[1]).resolve()
    out=ROOT/"evidence"
    regressions(scratch,out,admission(scratch,out))

