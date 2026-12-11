"""Build the qualification content manifest, or verify its staged/recovered bytes."""
from collections import Counter
import json
from pathlib import Path
import re
import sys
from admit import ROOT, PROTECTED, call, git, save, sha, snapshot, source

E=ROOT/"evidence"
MANIFEST="evidence/manifest.json"
identity="jenol <<owner-handle>-sketch@users.noreply.github.com>"
private_repo="<owner-handle>-sketch/latticedb-storage-contract-qual-02-evidence"
runs={"":"62c87058aa2b409ebd079c18f1c31d8a","-MODEL":"eed365b65f9c4fa9a81c58305afccaae","-VERIFY":"2a96e68f952d4a8d8d1ec8a072771b94"}
def read(name): return json.loads((E/name).read_text(encoding="utf-8-sig"))
def preserved():
    groups={"INV-01/AR":[f"AR-{i:02}" for i in range(1,13)],"FINDINGS-REGISTER":[f"SC-{i:03}" for i in range(1,27)],
            "unchanged open identifiers":["F-S64W-01","R1-04","H1"],"CONTRACT-01":[f"Q-{i}" for i in range(1,8)],
            "QUAL-01":[f"Q-QUAL-{i}" for i in range(1,9)],"REFINE-01":[f"Q-REF-{i}" for i in range(1,7)],
            "D-REF-12":[f"PO-{i}" for i in range(1,8)]}
    save(E/"preservation.json",dict(disposition="historical status retained",groups=groups,
         rem_defect_sources=["D-REM-05 Â§4","D-REM-06 Â§7","D-REM-07 Â§11","D-REM-08 Â§6","D-REM-16 Â§4"],proof_rows="proof-obligation-sources.json"))
def ledger():
    data=[
        ("Admission","Recovered five exact main tips from private GitHub into bare stores and checked both sets of objects.","evidence/admission.json"),
        ("Historical replay","Replayed QUAL-01, REFINE-01, incomplete REM-01 and the sealed candidate. Original output provenance gaps preserved.","evidence/historical-runs.json"),
        ("Independent model","Compared external issued and observed tokens to candidate output. Repeated the complete main fixture suite.","evidence/model-verification.json"),
        ("Material counterexample","A valid B2 snapshot restored after caller success loses the transaction under FC-3.","evidence/byte-witness.json"),
        ("Coverage and sensitivity","Audited all 16 families, negative controls, normative source mappings, and implementation gaps.","evidence/aggregate.json"),
        ("Preservation","Checked source and worktree identities and retained historical findings, proof obligations and runner receipts.","evidence/preservation.json"),
        ("Terminal decision","Disposition C. Withhold native implementation and stop for owner review. The sealing commit and separate recovery receipt identify the published bytes.","docs/D-Q2-15-terminal.md")]
    entries=[dict(id=f"L-{i:03}",subject=s,decision=d,evidence=e) for i,(s,d,e) in enumerate(data,1)]
    (ROOT/"ledger.jsonl").write_text("".join(json.dumps(x)+"\n" for x in entries),encoding="utf-8",newline="\n")
    md="# Qualification ledger\n\n"+"\n\n".join(f"### {r['id']} Â· {r['subject']}\n\n{r['decision']} [Evidence]({r['evidence']})" for r in entries)+"\n"
    (ROOT/"LEDGER.md").write_text(md,encoding="utf-8",newline="\n")
def check_history():
    assert [snapshot(p) for p in PROTECTED]==read("protected-before.json")==read("protected-after.json")
    for k,item in read("admission.json").items():
        assert snapshot(source(k))==item["canonical"],k
def checks():
    rows=read("experiment-results.json")+read("supplement-results.json")
    counts={f"E-Q2-{i:02}":dict(Counter(r["decision"] for r in rows if r["family"]==f"E-Q2-{i:02}")) for i in range(1,17)}
    assert dict(total=len(rows),experiments=counts)==read("aggregate.json")
    assert all(counts.values()) and len(rows)==491
    for r in read("findings.json"):
        assert any(t["family"]==r["family"] and t["case"]==r["case"] for t in rows),r["id"]
    mutations=[r for r in rows if r["family"]=="E-Q2-14"]
    assert len(mutations)==8 and all(all(r["actual"].values()) for r in mutations)
    primary=next(r for r in rows if r["case"]=="Q2-F01 minimal single-member restoration")
    assert primary["decision"]=="violation" and primary["actual"]["tokens"]==[] and primary["actual"]["completeness"]=="TRUE"
    w=read("byte-witness.json")
    assert w["intact"]==w["restored"] and not any(all(v) for v in w["legal_responses_intact_and_restored"].values())
    assert all(v["exit"]==0 for v in read("inv-verifiers.json").values())
    assert sha((ROOT/"qualify.py").read_bytes())==read("model-verification.json")["independent_sha256"]
    assert len(read("traceability.json"))==54
    assert {r["family"] for r in rows}==set(counts)
    reports=sorted((ROOT/"docs").glob("D-Q2-*.md"))
    assert [p.name[:7] for p in reports]==[f"D-Q2-{i:02}" for i in range(1,16)]
    for p in [*reports,ROOT/"README.md",ROOT/"LEDGER.md"]:
        for href in re.findall(r"\[[^\]]+\]\(([^)]+)\)",p.read_text(encoding="utf-8")):
            if "://" not in href: assert (p.parent/href).is_file(),(p,href)
    for r in map(json.loads,(ROOT/"ledger.jsonl").read_text().splitlines()):
        md=(ROOT/"LEDGER.md").read_text(encoding="utf-8")
        assert all(v in md for v in r.values())
    return dict(observations=len(rows),families=len(counts),controls=len(mutations),deliverables=len(reports),named_coverage=54)
def prepare():
    preserved()
    ledger()
    totals=checks()
    check_history()
    receipts={}
    for suffix,run in runs.items():
        name=ROOT.name+suffix
        path=Path("D:/workstation-ops/workstation-toolkit/state/receipts")/name
        dest=E/"workstation"/name
        dest.mkdir(parents=True,exist_ok=True)
        for ext in ["result.json","stdout.txt","stderr.txt"]:
            f=run+"."+ext
            (dest/f).write_bytes((path/f).read_bytes())
        d=json.loads((dest/(run+".result.json")).read_bytes().decode("utf-8-sig"))
        assert d["state"]=="Completed" and d["accountingStatus"]=="Complete" and not d["budgetViolations"]
        receipts[name]=dict(run=run,registry_state="Preserved",reconciliation_hold=False,guardian="absent",workspace="D:/temp/"+name)
    save(E/"terminal-verification.json",dict(disposition="C",counts=totals,baseline_snapshots_equal=True,checked_sources=list(read("admission.json")),
        ledger_twins_equal=True,check_scope="staged manifest and final private remote checks are executed separately",
        private_remote=private_repo,github_id=1482622777,github_node="R_kgDOWF8HOQ",workstation=receipts,
        failures_or_gaps=["Original historical stdout absent or empty in three baselines","One final verification preflight deferred for RAM, then admitted under the same budget",
                          "No native-device or production measurement","Candidate ledgers and completion deliverables disagree"],
        project_actions=["Evidence and qualification model only","Production implementation withheld","No package publication"]))
    files=[p for p in sorted(ROOT.rglob("*")) if p.is_file() and ".git" not in p.relative_to(ROOT).parts and p.relative_to(ROOT).as_posix()!=MANIFEST]
    save(ROOT/MANIFEST,dict(algorithm="SHA-256 raw bytes; excludes .git and this manifest",count=len(files),
         files=[dict(path=p.relative_to(ROOT).as_posix(),bytes=p.stat().st_size,sha256=sha(p.read_bytes())) for p in files]))
def validate(repo,rev):
    prefix=":" if rev=="index" else rev+":"
    names=(git(repo,"ls-files") if rev=="index" else git(repo,"ls-tree","-r","--name-only",rev)).decode().splitlines()
    m=json.loads(git(repo,"show",prefix+MANIFEST))
    assert set(names)=={r["path"] for r in m["files"]}|{MANIFEST}
    assert len(names)==m["count"]+1
    for r in m["files"]:
        b=git(repo,"show",prefix+r["path"])
        assert (len(b),sha(b))==(r["bytes"],r["sha256"]),r["path"]
    return len(names)
def remote_test(scratch):
    url="https://github.com/"+private_repo+".git"
    api=json.loads(call("gh","api","repos/"+private_repo,"--jq","{id,node_id,full_name,private,default_branch}"))
    assert api["id"]==1482622777 and api["private"] and api["default_branch"]=="main"
    dest=scratch/"remote.git"
    assert not dest.exists()
    call("git","clone","--bare",url,dest)
    assert not (dest/"objects/info/alternates").exists()
    assert git(dest,"for-each-ref","--format=%(refname)","refs/heads").decode().splitlines()==["refs/heads/main"]
    local_head=git(ROOT,"rev-parse","HEAD").decode().strip()
    assert git(dest,"rev-parse","main").decode().strip()==local_head
    assert not git(ROOT,"status","--porcelain")
    assert git(dest,"show","-s","--format=%an <%ae>%n%cn <%ce>","main").decode().splitlines()==[identity,identity]
    fsck=git(dest,"fsck","--full").decode()
    files=validate(dest,"main")
    check_history()
    tree=git(dest,"rev-parse","main^{tree}").decode().strip()
    assert tree==git(ROOT,"rev-parse","HEAD^{tree}").decode().strip()
    report=dict(repository=api,commit=local_head,tree=tree,fsck=fsck,files_verified=files,branch="main",protected_sources_equal=True,
        recovered_from=url,isolated_bare=str(dest),alternates=False,scope="only qualification evidence published")
    print(json.dumps(report,indent=2))
if __name__=="__main__":
    if sys.argv[1]=="prepare": prepare()
    elif sys.argv[1]=="index": print(validate(ROOT,"index"))
    elif sys.argv[1]=="recover": remote_test(Path(sys.argv[2]))
    else: raise SystemExit("use prepare, index, or recover <isolated-directory>")

