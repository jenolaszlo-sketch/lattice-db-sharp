import hashlib,json,subprocess
from pathlib import Path
ROOT=Path(__file__).resolve().parent
Q=ROOT.parent/"LATTICEDB-STORAGE-CONTRACT-QUAL-02"
def git(p,*args):
    return subprocess.check_output(["git","--no-optional-locks","-C",p,*args])
def sha(b): return hashlib.sha256(b).hexdigest()
def save(p,v):
    p.parent.mkdir(parents=True,exist_ok=True)
    p.write_text(json.dumps(v,indent=2,ensure_ascii=False)+"\n",encoding="utf-8",newline="\n")
def snapshot():
    previous=json.loads((Q/"evidence/admission.json").read_bytes())
    paths=[Path(v["canonical"]["path"]) for v in previous.values()]+[Q]+[Path(v["path"]) for v in json.loads((Q/"evidence/protected-before.json").read_bytes())]
    result={}
    for p in paths:
        untracked=git(p,"ls-files","--others","--exclude-standard","-z").decode().split("\0")
        result[str(p)]=dict(head_tree=git(p,"show","-s","--format=%H %T").decode().strip(),status=git(p,"status","--porcelain=v1","-z").decode(),diff=sha(git(p,"diff","--binary","HEAD")),index=sha(git(p,"diff","--cached","--binary")),untracked={s:sha((p/s).read_bytes()) for s in untracked if s})
    return result
if __name__=="__main__":
    target=ROOT/"evidence/before.json"
    assert not target.exists()
    save(target,snapshot())

