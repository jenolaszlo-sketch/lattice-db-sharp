"""Final private remote proof, emitted to the qualified runner's sealed stdout receipt."""
from pathlib import Path
import json,subprocess,sys
from snapshot import ROOT,git,snapshot
from verify import read,validate
name="<owner-handle>-sketch/latticedb-storage-contract-feas-01-evidence"
url="https://github.com/"+name+".git"
meta=json.loads(subprocess.check_output(["gh","api","repos/"+name,"--jq","{full_name,id,node_id,private,default_branch}"]))
assert meta["private"] and meta["id"]==1483600991 and meta["full_name"]==name and meta["default_branch"]=="main"
repo=Path(sys.argv[1])/"recovered.git"
assert not repo.exists()
subprocess.run(["git","clone","--bare",url,repo],check=True)
assert not (repo/"objects/info/alternates").exists()
assert git(repo,"for-each-ref","--format=%(refname)","refs/heads").decode().splitlines()==["refs/heads/main"]
assert git(repo,"show","-s","--format=%H %T","main")==git(ROOT,"show","-s","--format=%H %T","main")
assert git(repo,"show","-s","--format=%an <%ae>%n%cn <%ce>","main").decode().splitlines()==["jenol <<owner-handle>-sketch@users.noreply.github.com>"]*2
assert not git(ROOT,"status","--porcelain")
fsck=git(repo,"fsck","--full").decode()
files=validate(repo,"main")
assert snapshot()==read("before.json")
print(json.dumps(dict(github=meta,commit_tree=git(repo,"show","-s","--format=%H %T","main").decode().strip(),
    files_verified=files,fsck=fsck,isolated=str(repo),alternates=False,unchanged_snapshots=9,
    retained_scratch=[dict(workspace=str(p),files=sum(1 for f in p.rglob("*") if f.is_file()),bytes=sum(f.stat().st_size for f in p.rglob("*") if f.is_file())) for p in (Path("D:/temp")/(ROOT.name+"-"+n) for n in ("ADMIT","MODEL",Path(sys.argv[1]).name.removeprefix(ROOT.name+"-")))]),indent=2))

