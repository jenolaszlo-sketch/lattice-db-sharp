"""Recover all six Git objects in isolation. Preserve declared and actual manifest semantics."""
import json,re,subprocess,sys
from pathlib import Path
from snapshot import ROOT,Q,git,save,sha,snapshot
E=ROOT/"evidence"
PINS=["71c91043b5bf26937217c290cee754bb081be39d","9e0c4d891892b98ca7d187b438a34292a8f2f929","9b6cc3507fd972595ebaddfb215febc7e0a989ea","c7fa5b03ddc4ae46adbd93ecb12a3b674fe75662","d62755ba6af54ce83f270bd1bdd19704d1fcfb4a","d54b190b7009f21ea4a93289e074d415e01b2435"]
def remote(name):
    return json.loads(subprocess.check_output(["gh","api","repos/"+name,"--jq","{full_name,id,node_id,private,default_branch}"]))
def main(scratch):
    inventory=json.loads(git(Q,"show",PINS[-1]+":evidence/admission.json"))
    sources=[(Path(v["canonical"]["path"]),v["github"]["full_name"],v["commit"],v["tree"]) for v in inventory.values()]
    sources.append((Q,"<owner-handle>-sketch/latticedb-storage-contract-qual-02-evidence",PINS[-1],"c8fcd2a74295fead7becd2e0e49aa68658e8e703"))
    assert [r[2] for r in sources]==PINS
    reports=[]
    for local,name,pin,tree in sources:
        repo=scratch/(name.split("/")[-1]+".git")
        url="https://github.com/"+name+".git"
        meta=remote(name)
        assert meta["private"] and meta["full_name"]==name
        subprocess.run(["git","clone","--bare",url,repo],check=True)
        assert not (repo/"objects/info/alternates").exists()
        assert git(repo,"rev-parse","main").decode().strip()==pin
        assert git(repo,"rev-parse",pin+"^{tree}").decode().strip()==tree
        files=git(repo,"ls-tree","-r","--name-only",pin).decode().splitlines()
        item=dict(github=meta,origin=url,commit=pin,tree=tree,fsck=git(repo,"fsck","--full").decode(),files=files,manifests={})
        for path in [p for p in files if "evidence-manifest" in p or p=="evidence/manifest.json"]:
            data=json.loads(git(repo,"show",pin+":"+path).decode("utf-8-sig"))
            results=[]
            for row in data["files"]:
                p=row["path"].replace("\\","/")
                b=git(repo,"show",pin+":"+p)
                c=(local/p).read_bytes()
                def match(v):return sha(v).lower()==row["sha256"].lower() and len(v)==row["bytes"]
                if match(b): verdict="blob"
                elif match(b.replace(b"\r\n",b"\n").replace(b"\n",b"\r\n")):verdict="CRLF form of blob"
                elif match(c) and b.replace(b"\r\n",b"\n")==c.replace(b"\r\n",b"\n"):verdict="mixed checkout endings equivalent to pinned content"
                elif "ARCH-INV" in local.name and p in ("LEDGER.md","machine-readable/ledger.jsonl"):
                    verdict="historical insertion-only ledger; pinned verifiers below"
                else: verdict="unexplained"
                results.append(dict(path=p,status=verdict,expected=row["sha256"],blob_sha256=sha(b)))
            item["manifests"][path]=results
            assert not any(r["status"]=="unexplained" for r in results)
        if "ARCH-INV" in local.name:
            item["verifiers"]={}
            for script in sorted((local/"tools").glob("verify-sealed*.py")):
                assert git(local,"diff","HEAD","--",str(script))==b""
                item["verifiers"][script.name]=subprocess.check_output([sys.executable,"-B",script],cwd=local).decode("utf-8")
        reports.append(item)
    save(E/"admission.json",reports)
    save(E/"admission-snapshot.json",snapshot())
if __name__=="__main__":main(Path(sys.argv[1]))

