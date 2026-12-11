"""Audit FEAS evidence identities, recorded decisions, source spans and complete manifest."""
import json,re,sys
from collections import Counter
from pathlib import Path
from snapshot import ROOT,git,save,sha,snapshot
E=ROOT/"evidence"
M="evidence/manifest.json"

def read(name):return json.loads((E/name).read_bytes())
def checked_summary():
    c=read("core.json")
    assert all(c["gates"].values()) and len(c["mutations"])==10 and all(r["control_accepted"] and not r["mutant_accepted"] and r["detected"] for r in c["mutations"])
    assert c["decisive"]["synthetic_member_bytes"]==c["decisive"]["second_synthetic_member_bytes"]
    assert c["classes"]["Q2-F01 pair"]["empty_classes"]==1
    for cmd in read("model-commands.json"):
        assert cmd["exit"]==0 and sha((ROOT/cmd["script"]).read_bytes())==cmd["sha256"]
    life=read("lifecycle.json")
    counts={k:dict(Counter(r["decision"] for r in life["rows"] if r["family"]==k)) for k in life["counts"]}
    assert counts==life["counts"]
    restore=read("restore-sets.json")
    extra=Counter(r["family"] for r in restore)
    assert all(r["safe"] for r in restore if r.get("within_one_replacement"))
    assert set(counts)|set(c["experiments"])|set(extra)=={f"E-F{i:02}" for i in range(1,21)}
    cache={}
    for row in read("traceability.json"):
        key=row["repository"],row["commit"],row["path"]
        if key not in cache:
            cache[key]=git(ROOT.parent/key[0],"show",key[1]+":"+key[2]).decode("utf-8-sig").splitlines()
        assert row["source_text"]=="\n".join(cache[key][row["first_line"]-1:row["last_line"]]),key
    for name in ("research","findings"):
        rows=list(map(json.loads,(E/(name+"-ledger.jsonl")).read_text(encoding="utf-8").splitlines()))
        md=(ROOT/(name.upper()+"-LEDGER.md")).read_text(encoding="utf-8")
        assert re.findall(r"^### ([LF]-\d+)",md,re.M)==[r["id"] for r in rows]
        for r in rows:assert all(v in md for v in r.values()) and (ROOT/r["evidence"]).is_file()
    reports=sorted((ROOT/"docs").glob("D-F*.md"))
    assert [p.name[:5] for p in reports]==[f"D-F{i:02}" for i in range(1,19)]
    for p in [*reports,ROOT/"README.md"]:
        for href in re.findall(r"\[[^\]]+\]\(([^)]+)\)",p.read_text(encoding="utf-8")):
            if "://" not in href and href!="../evidence/summary.json":assert (p.parent/href.split("#")[0]).exists(),(p,href)
    for job in ("ADMIT","MODEL"):
        path=E/"workstation"/job
        seal=json.loads((path/"Seal.json").read_bytes().decode("utf-8-sig"))
        assert seal["state"]=="Preserved"
        for row in seal["seal"]:assert sha((path/row["path"]).read_bytes())==row["sha256"].lower()
    return dict(disposition="B",families=20,core_cuts=len(c["cuts"]),core_histories=len(c["histories"]),
                core_experiments=c["experiments"],core_edges=c["bounds"]["edges"],
                classes={k:dict(empty=v["empty_classes"],classes=v["classes"],histories=v["histories"]) for k,v in c["classes"].items()},
                lifecycle_counts=counts,lifecycle_total=len(life["rows"]),additional_rows=extra,qualified_controls=len(c["mutations"]),
                normative_source_spans=len(read("traceability.json")),source_snapshots_equal=True,deliverables=len(reports),retained_inputs=len(read("admission.json")))
def seal():
    save(E/"summary.json",checked_summary())
    assert read("before.json")==read("after.json")==snapshot()
    files=[p for p in sorted(ROOT.rglob("*")) if p.is_file() and ".git" not in p.relative_to(ROOT).parts and p.relative_to(ROOT).as_posix()!=M]
    save(ROOT/M,dict(algorithm="SHA256 over raw repository bytes, excluding this manifest and .git",count=len(files),
         files=[dict(path=p.relative_to(ROOT).as_posix(),size=p.stat().st_size,sha256=sha(p.read_bytes())) for p in files]))
def validate(repo,rev):
    prefix=":" if rev=="index" else rev+":"
    paths=(git(repo,"ls-files") if rev=="index" else git(repo,"ls-tree","-r","--name-only",rev)).decode().splitlines()
    manifest=json.loads(git(repo,"show",prefix+M))
    assert len(paths)==manifest["count"]+1
    assert set(paths)=={M}|{row["path"] for row in manifest["files"]}
    for row in manifest["files"]:
        b=git(repo,"show",prefix+row["path"])
        assert len(b)==row["size"] and sha(b)==row["sha256"],row
    return len(paths)
if __name__=="__main__":
    if sys.argv[1]=="seal":seal()
    elif sys.argv[1]=="index":print(validate(ROOT,"index"))

