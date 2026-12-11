"""Evidence-coverage experiment, independent byte witness and historical integrity checks."""
import json
import re
import subprocess
import sys
from pathlib import Path
from collections import Counter
import witness
from admit import ROOT,source,save,sha,git
from qualify import load_model,inspect,Media,Note,Client,judge

OUT=ROOT/"evidence"
def read(name): return json.loads((OUT/name).read_text(encoding="utf-8-sig"))
def main():
    scratch=Path(sys.argv[1])/"scratch"
    scratch.mkdir(parents=True,exist_ok=True)
    witness.main()
    before=(OUT/"byte-witness.json").read_bytes()
    witness.main()
    assert before==(OUT/"byte-witness.json").read_bytes()
    validators={}
    for script in ("verify-sealed-integrity.py","verify-sealed-blobs.py"):
        repo=source("ARCH-INV-01")
        result=subprocess.run([sys.executable,"-B",repo/"tools"/script],cwd=repo,capture_output=True)
        validators[script]={"exit":result.returncode,"stdout":result.stdout.decode("utf-8","replace"),"stderr":result.stderr.decode("utf-8","replace")}
    save(OUT/"inv-verifiers.json",validators)

    m,_=load_model("CONTRACT-REFINE-REM-01",scratch)
    independent=witness.crc32c(b"123456789")
    candidate=m.EvidenceRecord()._crc32c(b"123456789")
    rows=[]
    def add(family,name,fixture,actual,decision,trace=()):
        rows.append(dict(family=f"E-Q2-{family:02}",case=name,fixture=fixture,trace=list(trace),actual=actual,decision=decision))
    add(5,"CRC32C check vector","123456789",{"standard":hex(independent),"candidate":hex(candidate)},"model-defect" if candidate!=independent else "supported")
    for subset in read("byte-witness.json")["byte_masks"]:
        add(5,"one synthetic record, individual changed bytes",subset["new_bytes"],subset,"checked")
    for f,color in [((),0),(("A",),1)]:
        add(6,"fresh-token query after uncertain outcome",{"observed":f,"same_provisional_media":True},
            {"token":"A","certified_at_B":False,"required_preservation_after_observed_success":bool(color)},"indistinguishable-token-history")
    # Model excludes API objects and device operations: directly challenge the other
    # expressible format/record checks rather than assigning a blanket coverage pass.
    for name,state,code in [
        ("foreign family member",{"data_uuid":"different"},-23),("unsupported version",{"wal_format_version":99},-24),
        ("damaged payload type",{"frame_type_ok":[False]},-22),("missing required data file",{"data_present":False},-21)]:
        s=m.make_state([0])
        modeled=all(hasattr(s,k) for k in state)
        for k,v in state.items():
            setattr(s,k,v)
        v=m.recover(s)
        add(16,name,state,dict(field_modeled=modeled,required_code=code,observed=v.code,verdict=v.verdict.value),
            "unrepresented" if not modeled else "supported" if v.verdict.value=="REFUSED" and v.code==code else "model-defect")
    # Two independently witnessed histories of batch membership; valid singleton
    # records are inconsistent with the caller's single two-token batch promise.
    for flags in [(1,0),(0,1)]:
        media=Media(("A","B"),(Note("A",0,flags[0]),Note("B",1,flags[1])),2)
        actual=inspect(m,media)
        add(6,"inconsistent publication records for one external batch",dict(batch=["A","B"],flags=flags),actual,
            "model-gap" if actual["verdict"]=="COMPLETE" else "supported",["issue one batch","present two per-member records","validate against expected single batch record"])
    # Actual combined protocol sequence with independently tagged legacy, data
    # image, WAL and receipt journal. Only the v4 delta is projected to the
    # candidate; generation activation and restart are explicit assumptions.
    for migrated in (False,True):
        for publish in ("old","mixed","new"):
            for interrupted in range(3):
                image=("legacy-X",) if migrated else ()
                tokens=("A","B")
                active=2 if publish=="new" else 1
                stage1=Media(tokens,(Note("A",0),Note("B",1,0)),2,active,2 if publish=="mixed" else active)
                # Full commit acknowledged; FC-3 restores only tail flag to B2.
                ledger=Client(tokens,tokens)
                actual=inspect(m,stage1)
                for _ in range(interrupted):
                    assert inspect(m,stage1)==actual
                add(12,"commit, checkpoint selection, restore and interrupted inspection",
                    {"legacy_uncertified":image,"active":active,"publish":publish,"interruptions":interrupted,"receipts":tokens},actual,
                    "supported" if judge(ledger,actual) else "violation",
                    ["establish initial origin","acknowledge A and B","select checkpoint namespace "+publish,
                     "restore consistent B2 evidence member","interrupt inspection"]+["reopen"]*interrupted)
    # Requirements are inventoried independently from the upstream model assertions.
    specs={}
    def bind(keys,families,status):
        for k in keys.split():
            specs[k]=(families,status)
    bind("R1 O-1 O-2 O-8 S-02 S-03 INV-1 INV-8 R-E3",[2,3,13],"violated")
    bind("S-01 O-6 R-E5",[4,5,6],"outcome interface incomplete")
    bind("O-3 O-4 S-04 S-05 S-06 S-07 INV-5",[7,8,11],"native ownership and effects unproved")
    bind("O-5 S-08 S-09 INV-7 R-E2",[7,8,9],"conditional or inconsistent")
    bind("O-7 INV-9 R-E4",[2,10],"model counterexample")
    bind("INV-2 INV-3 INV-4",[2,3,5],"bounded validation only")
    bind("INV-6 R-E1",[2,3,5],"historical monotonicity unestablished")
    bind("INV-10",[3,4,5],"boundary predicate conflicts with R1")
    bind("INV-11 R-E6",[7,10,11,12],"writable replay unproved")
    bind("FC-1",[4,7,11],"intact kill progress conditional")
    bind("FC-2",[3,5],"bounded damage cases")
    bind("FC-3",[3],"violated")
    bind("FC-4",[3],"excluded")
    bind("E1 E2 E3 E4 E5 E6 E7",[3,5,8,9],"assumption retained")
    bind("-20 -21 -22",[2,3,5,16],"bounded or incomplete detection")
    bind("-23 -24 -25",[6,16],"unsupported or incomplete model")
    bind("Disposition-A",[1],"upstream ownership retained")
    bind("SC-005",[4,6],"wording obligation retained")
    paths={"base":("CONTRACT-01","docs/D-02-*"),"owner":("ARCH-INV-01","STORAGE-CORRECTNESS-CONTRACT.md"),
           "rem":("CONTRACT-REFINE-REM-01","docs/D-REM-12-*"),"env":("CONTRACT-01","docs/D-03-*"),
           "res":("CONTRACT-REFINE-REM-01","docs/D-REM-16-*"),"terms":("CONTRACT-01","docs/D-07-*")}
    clauses=[]
    for k,(families,status) in specs.items():
        doc=("owner" if k.startswith("S-") else "res" if k.startswith("R-E") else "rem" if k.startswith(("INV-","-")) else
             "env" if re.fullmatch(r"E\d|FC-\d",k) else "terms" if k=="SC-005" else "base")
        repo,pattern=paths[doc]; path=next(source(repo).glob(pattern))
        needle=k.replace("Disposition-A","Disposition A")
        hits=[(i,s) for i,s in enumerate(path.read_text(encoding="utf-8-sig").splitlines(),1) if re.search(r"(?<![\w-])"+re.escape(needle)+r"(?![\w-])",s)]
        # For numbered requirements prefer the defining row/invariant to mentions in prose.
        defined=[h for h in hits if h[1].lstrip("| *\x60-").startswith(needle.lstrip("-")) or h[1].startswith("| **"+needle)]
        assert hits,k
        line,clause=(defined or hits)[0]
        clauses.append(dict(id=k,repository=repo,source=path.relative_to(source(repo)).as_posix(),line=line,source_text=clause,
                            experiments=[f"E-Q2-{n:02}" for n in families],assessment=status))
    save(OUT/"traceability.json",clauses)
    sources=read("admission.json")
    for r in clauses:
        add(16,r["id"],dict(source=r["source"],line=r["line"],commit=sources[r["repository"]]["commit"]),
            dict(assessment=r["assessment"],evidence=r["experiments"]),"accounted")
    # Source-level disposition covers clauses outside the named invariant lists.
    doc=next(source("CONTRACT-REFINE-REM-01").glob("docs/D-REM-12-*"))
    sections=[(i,s) for i,s in enumerate(doc.read_text(encoding="utf-8-sig").splitlines(),1) if s.startswith("## ")]
    cross=[("1","format and UUID scope incomplete"),("4","caller events distinguished"),("3","boundary falsified"),
           ("4,5,6","three barriers, batch and early persistence"),("4,6","uncertain outcome interface incomplete"),
           ("2,3,5,7,10,11","invariant rows above"),("2,3,5,16","typed outcomes partial"),
           ("3,10","false completeness observed"),("7,8","native ownership unproved"),
           ("3,9","environmental and excluded classes retained"),("4,6","wording and observation limits")]
    assert len(sections)==len(cross)
    for (line,title),(targets,decision) in zip(sections,cross):
        add(16,title,dict(source=doc.name,line=line),dict(experiment_numbers=targets,assessment=decision),"accounted")
    # Identity preservation: keep source-local aliases, including collisions, verbatim.
    refs={}
    for key in ["CONTRACT-REFINE-01","CONTRACT-REFINE-REM-01"]:
        for p in sorted(source(key).glob("docs/*.md")):
            matches=[dict(line=i,text=s) for i,s in enumerate(p.read_text(encoding="utf-8-sig").splitlines(),1) if re.search(r"\bPO-\d+",s)]
            if matches: refs[key+"/"+p.name]=matches
    save(OUT/"proof-obligation-sources.json",refs)
    save(OUT/"supplement-results.json",rows)
    all_rows=read("experiment-results.json")+rows
    counts={f"E-Q2-{i:02}":dict(Counter(r["decision"] for r in all_rows if r["family"]==f"E-Q2-{i:02}")) for i in range(1,17)}
    assert all(counts.values())
    save(OUT/"aggregate.json",dict(total=len(all_rows),experiments=counts))
if __name__=="__main__":
    main()

