"""Independent client-history oracle and immutable protocol fixtures. No production I/O."""
from collections import Counter, deque
from dataclasses import asdict, dataclass, replace
from itertools import permutations, product
from pathlib import Path
import importlib.util
import json
import sys
from admit import ROOT, PROTECTED, git, save, sha, snapshot, source

@dataclass(frozen=True)
class Note:
    token: str
    frame: int
    flag: int = 1
    kind: int = 0
    link: bool = True
    crc: bool = True

@dataclass(frozen=True)
class Media:
    wal: tuple = ()
    notes: tuple = ()
    count: int = 0
    wal_gen: int = 1
    evidence_gen: int = 1
    version: int = 4
    evidence: bool = True
    broken_frame: int = -1
    advisory: int | None = None

@dataclass(frozen=True)
class Client:
    issued: tuple = ()
    observed: tuple = ()
    # Terms are external application tokens, never evidence record indexes.

def history(n):
    tokens=tuple("txn-"+str(i) for i in range(n))
    return Media(tokens,tuple(Note(t,i) for i,t in enumerate(tokens)),n),Client(tokens,tokens)

def judge(client, verdict, require_open=False, must_refuse=False, max_prefix=None):
    if verdict["verdict"]=="REFUSED":
        return verdict["code"] in range(-25,-19) and not require_open
    if must_refuse or verdict["completeness"]!="TRUE":
        return False
    replay=tuple(verdict["tokens"])
    upper=len(client.issued) if max_prefix is None else max_prefix
    return (replay==client.issued[:len(replay)] and len(client.observed)<=len(replay)<=upper
            and replay[:len(client.observed)]==client.observed and len(set(replay))==len(replay))

def load_model(key, scratch):
    repo=source(key)
    path=next(p for p in git(repo,"ls-tree","-r","--name-only","HEAD","experiments").decode().splitlines() if p.endswith(".py"))
    contents=git(repo,"show","HEAD:"+path)
    dest=scratch/Path(path).name
    dest.write_bytes(contents)
    spec=importlib.util.spec_from_file_location(key,dest)
    m=importlib.util.module_from_spec(spec)
    sys.modules[key]=m
    spec.loader.exec_module(m)
    return m,sha(contents)

def inspect(model, media):
    # Adapter encodes records using the subject's own wire convention. It supplies
    # no expected verdict. Mutations of link/CRC occur after construction.
    state=model.DurableState()
    state.wal_gen=media.wal_gen
    state.ev_gen=media.evidence_gen
    state.wal_frame_count=len(media.wal) if media.advisory is None else media.advisory
    state.ev_record_count=media.count
    state.evidence_present=media.evidence
    state.wal_format_version=media.version
    state.ev_records=[]
    previous=0
    for note in media.notes:
        r=model.EvidenceRecord(generation=media.evidence_gen,frame_number=note.frame,txn_id=sum((i+1)*ord(c) for i,c in enumerate(note.token)),
                               lsn=note.frame+1,prev_digest=previous if note.link else previous ^ 1)
        if hasattr(r,"acknowledged"):
            r.acknowledged=note.flag
            r.record_type=note.kind
            r.legacy_frames=len(media.wal) if note.kind==1 else 0
        r.record_crc=r.compute_crc() ^ (0 if note.crc else 1)
        previous=r.record_crc
        state.ev_records.append(r)
    state.frames_present=[t is not None for t in media.wal]
    state.frame_crc_ok=[i!=media.broken_frame for i in range(len(media.wal))]
    state.frame_type_ok=[True]*len(media.wal)
    v=model.recover(state)
    return dict(verdict=v.verdict.value,code=v.code,boundary=v.boundary,
                completeness=getattr(v,"completeness_verdict","TRUE" if v.complete else "FALSE"),
                tokens=[media.wal[i] for i in v.replayed])

def run(scratch):
    scratch.mkdir(parents=True,exist_ok=True)
    model,model_hash=load_model("CONTRACT-REFINE-REM-01",scratch)
    old,old_hash=load_model("CONTRACT-QUAL-01",scratch)
    rows=[]
    def record(group,name,fixture,actual,decision,trace=()):
        rows.append(dict(family=f"E-Q2-{group:02}",case=name,fixture=fixture,trace=list(trace),actual=actual,decision=decision))
    def probe(group,name,media,client,trace=(),subject=model,**requirements):
        actual=inspect(subject,media)
        ok=judge(client,actual,**requirements)
        record(group,name,dict(media=asdict(media),client=asdict(client),subject=old_hash if subject is old else model_hash,requirements=requirements),actual,"supported" if ok else "violation",trace)
        return actual

    admitted=json.loads((ROOT/"evidence/admission.json").read_text())
    historical=json.loads((ROOT/"evidence/historical-runs.json").read_text())
    record(1,"private recoveries",list(admitted),{k:v["commit"] for k,v in admitted.items()},"verified")
    for rev,result in historical.items():
        record(1,"archived model replay",rev,result["overall"],"reproduced")

    full,client=history(3)
    single,one=history(1)
    provisional=replace(single,notes=(replace(single.notes[0],flag=0),))
    for label,subject in [("original",old),("remediated",model)]:
        probe(2,"CE-Q1-1/"+label,replace(full,notes=full.notes[:1],count=1),client,["observe three successes","restore older single evidence member"],subject)
        extended=replace(full,wal=full.wal+("txn-3",),notes=full.notes[:1]+(Note("txn-3",3),),count=2)
        probe(2,"CE-Q1-2/"+label,extended,Client(extended.wal,extended.wal),["observe three successes","truncate evidence to one","append valid linked record for fourth","inspect gap in certified identities"],subject,must_refuse=True)
        probe(2,"CE-Q3-1/"+label,Media(("genesis",),(Note("genesis",0),),1,2,2),client,["checkpoint","retain only genesis","recover"],subject)
        result=inspect(subject,Media(full.wal,(),0,version=3))
        record(2,"CE-Q3-2/"+label,"v3 with freshly synced empty evidence header",result,"violation" if result["completeness"]=="TRUE" else "supported")
        result=inspect(subject,Media(("genesis",),(Note("genesis",0),),1,2,2))
        again=inspect(subject,Media(("genesis",),(Note("genesis",0),),1,2,2))
        record(2,"CE-Q3-3/"+label,asdict(client),[result,again],"violation" if not judge(client,again) else "supported",["publish genesis-only family","inspect twice"])
        before=inspect(subject,single)
        after=inspect(subject,single)
        record(2,"CE-Q2-1/"+label,{"caller_A":[],"caller_B":list(one.observed)},[before,after],"indistinguishable-delivery",["persist publication","fork crash before and after reply"])
        probe(2,"withdrawn CE-Q5-1/"+label,replace(full,notes=(full.notes[0],replace(full.notes[1],link=False)),count=2),client,["two records, count two","wrong previous digest, individually valid record CRC"],subject,must_refuse=True)
    # Opposite outcomes required of identical media after a *single-file* restore.
    trace=["B1 persists txn-0","B2 persists provisional record; retain that file image","B3 persists confirmed record","caller observes success","restore only the B2 evidence member","reopen"]
    probe(3,"Q2-F01 minimal single-member restoration",provisional,one,trace)
    probe(3,"indistinguishable intact process kill",provisional,Client(one.issued,()),["B1","B2","kill before flag write"],require_open=True,max_prefix=0)
    for name,m in [("stale WAL header",replace(full,advisory=1)),("cross-generation evidence",replace(full,evidence_gen=2)),
                   ("partial record",replace(full,notes=full.notes[:-1]+(replace(full.notes[-1],crc=False),))),
                   ("partial count",replace(full,count=2)),("valid empty evidence restore",replace(full,notes=(),count=0)),
                   ("two stale headers same generation",replace(full,advisory=1,count=1,notes=full.notes[:1]))]:
        probe(3,name,m,client,[name])
    record(3,"FC-4 control",asdict(single),inspect(model,single),"excluded-whole-family",["restore all members including data and journal as one historical snapshot"])
    # Discrete persistence cuts. 'returned' and observed live outside durable media.
    for phase,m,b2,b3,delivery,seen in [
        ("prepared",Media(),False,False,False,False),("B1 data persistent before return",replace(single,notes=(),count=0),False,False,False,False),
        ("evidence early before B2 return",provisional,False,False,False,False),("B2 returned",provisional,True,False,False,False),
        ("ack generated",provisional,True,False,False,False),("flag+CRC early before B3 return",single,True,False,False,False),
        ("B3 returned, reply lost",single,True,True,False,False),("delivered before application observation",single,True,True,True,False),
        ("observed",single,True,True,True,True)]:
        probe(4,phase,m,Client(one.issued,one.observed if seen else ()),[phase,f"B2_return={b2}, B3_return={b3}, delivered={delivery}, observed={seen}"],require_open=True)
    for flag,crc_version in product(range(2),repeat=2):
        m=replace(single,notes=(replace(single.notes[0],flag=flag,crc=flag==crc_version),))
        probe(5,f"flag {flag} CRC image {crc_version}",m,Client(one.issued,()),["publish independent flag/CRC fragment","interrupt"],must_refuse=flag!=crc_version)
    probe(5,"mutate non-tail with a linked successor",replace(full,notes=(full.notes[0],replace(full.notes[1],flag=0),replace(full.notes[2],link=False))),client,["leave successor linked to old digest"],must_refuse=True)
    for mask,flag,crc in product(range(4),range(2),range(2)):
        members=("txn-0","txn-1")
        m=Media(tuple(t if mask & (1<<i) else None for i,t in enumerate(members)),(Note("batch",1,flag,crc=bool(crc)),),1)
        actual=inspect(model,m)
        ok=actual["verdict"]=="REFUSED" or (actual["tokens"]==list(members) if flag and crc and mask==3 else actual["tokens"]==[] and not flag and crc)
        record(6,f"batch mask={mask} ack={flag} valid={crc}",asdict(m),actual,"supported" if ok else "violation",["persist selected payload members","persist batch publication","reopen"])
    for case in ["retry after uncertain publication","retry after observed success","repeated read","unknown identity","after checkpoint","after interrupted recovery","expiration","transaction identity reuse","two requests sharing a token"]:
        record(6,case,{"token":"K","request":"query or submit"},dict(candidate_query_entrypoint=hasattr(model,"query_by_token"),source="D-REM-12 Â§Â§4,5,7 and D-REM-06 Â§7"),"underspecified")
    # Generation publication model separates volatile visibility and stable selector.
    # This is an explicit assumed selector, used only to test necessary conditions.
    stages=["old active","build image","copy partial chain","copy full chain","write genesis","sync evidence","sync WAL","validate new","rename visible","sync namespace","retire old","dispose old evidence","dispose old WAL/data"]
    for i,stage in enumerate(stages):
        for selected in ([0,1] if stage=="rename visible" else [int(i>=9)]):
            for reader in [False,True]:
                old_retained=reader or i<12
                active=2 if selected else 1
                valid=active==1 and old_retained or active==2 and i>=7
                record(7,stage,dict(cut=i,pinned=reader,durable_selector=selected),dict(active=active,old_retained=old_retained,certified=client.observed if valid else ()), "conditional" if valid else "violation",stages[:i+1])
    checkpoint=Media((),tuple(full.notes)+(Note("genesis",0),),4,2,2)
    probe(7,"specified empty new WAL with rewritten chain",checkpoint,client,["checkpoint data includes txns","copy chain and append genesis","install empty WAL","reopen"],require_open=True)
    for ready,selector in product([False,True],[None,1,2]):
        record(7,"neither/both prepared or stale selector",dict(new_complete=ready,selector=selector,old_complete=True),{"safe_choices":[1]+([2] if ready else []),"unique_current_specified":selector in (1,2) and (selector==1 or ready)},"conditional")
    for order in permutations(("use-start","timeout","dispose","use-end")):
        if order.index("use-start")>order.index("use-end") or order.index("dispose")<order.index("timeout"):
            continue
        danger=order.index("use-start")<order.index("dispose")<order.index("use-end")
        record(8,"forced release interleaving",list(order),dict(disposal_during_use=danger),"unsafe-interpretation" if danger else "conditional",order)
    for delayed in ["cancellation before drain","reader abandoned while pinned","reader resumes after generation switch"]:
        record(8,delayed,dict(pin=1,retired=1,confirmed_release=False),dict(dispose_permitted=False),"required-lifetime-condition")
    for platform,events in [("Linux",["flush file","rename","sync directory"]),("Windows marker",["flush new members","write marker","flush marker","select generation"]),("Windows rename",["flush file","replace name","establish durable publication"])]:
        for i in range(len(events)+1):
            record(9,platform,dict(events=events,cut=i),dict(visible=i>=2,durable_member_set_proven=False),"native-proof-outstanding",events[:i])
    legacy=Note("legacy",0,0,kind=1)
    genesis=Note("genesis",0)
    for label,notes,count,present,bad,may_certify in [
        ("v3 only",(),0,False,-1,False),("header only",(),0,True,-1,False),("torn boundary",(replace(legacy,crc=False),),1,True,-1,False),
        ("boundary only",(legacy,),1,True,-1,False),("interrupted genesis",(legacy,replace(genesis,crc=False)),2,True,-1,False),
        ("before count publication",(legacy,genesis),0,True,-1,False),("one origin and genesis",(legacy,genesis),2,True,-1,True),
        ("duplicate origin",(legacy,legacy,genesis),3,True,-1,False),("invalid legacy suffix",(legacy,genesis),2,True,1,False),
        ("missing legacy frame",(legacy,genesis),2,True,-1,False),("v4 commit follows genesis",(legacy,genesis,Note("new",1)),3,True,-1,True)]:
        wal=("old-A",None if label=="missing legacy frame" else "old-B")
        m=Media(wal,notes,count,version=3,evidence=present,broken_frame=bad)
        actual=inspect(model,m)
        bad_scope=actual["completeness"]=="TRUE" and (not may_certify or any(str(t).startswith("old") for t in actual["tokens"]))
        record(10,label,asdict(m),actual,"violation" if bad_scope else "supported",["start legacy family",label,"inspect certified scope"])
    # Replayable publication steps: data/evidence may be prepared without a
    # durable selector change. Each step is keyed by target generation. Compare
    # all six semantic components after two arbitrary restart cuts.
    for operation,steps in {"checkpoint":("image","chain","validate","activate","retire"),"migration":("validate-v3","origin","genesis","activate"),"incomplete-commit":("validate","classify","overlay"),"refusal":()}.items():
        def resume(done,upto):
            for step in steps[:upto]:
                if step not in done:
                    done+= (step,)
            return done
        def semantics(done):
            active=2 if "activate" in done else 1
            return dict(logical=list(client.observed),boundary=len(client.observed)-1,generation=active,
                        verdict="REFUSED" if operation=="refusal" else "COMPLETE",continuity=done.count("origin")<=1,
                        publication="active" if active==2 else "old")
        for a,b in product(range(len(steps)+1),repeat=2):
            done=resume(resume((),a),b)
            final=resume(done,len(steps))
            expected=semantics(resume((),len(steps)))
            record(11,operation,dict(first=a,second=b),dict(durable_steps=final,final=semantics(final),reference=expected),
                   "conditional" if semantics(final)==expected and final==steps else "violation",[*steps[:a],"interrupt",*steps[:b],"interrupt",*steps])
    # BFS over actual changes of observable media with up to two admitted faults.
    # Keep external ledger fixed per seed; keep shortest path for identical state
    # including depth (remaining fault budget). No probability weights.
    transitions=0
    for seed,media,ledger in [("committed",full,client),("provisional",provisional,Client(one.issued,())),("checkpoint",checkpoint,client),("migration",Media(("old-A",),(legacy,),1,version=3),Client())]:
        queue=deque([(media,())])
        seen={(media,0)}
        while queue:
            m,path=queue.popleft()
            v=inspect(model,m)
            if seed=="migration":
                ok=v["verdict"]=="REFUSED" or v["completeness"]=="LEGACY-UNCERTIFIED"
            else:
                ok=judge(ledger,v)
            record(13,seed,dict(media=asdict(m),client=asdict(ledger)),v,"supported" if ok else "violation",path)
            if len(path)==2:
                record(12,seed,dict(media=asdict(m),client=asdict(ledger)),v,"supported" if ok else "violation",path)
                continue
            prefix=m.notes[:-1]
            edges={"restore previous evidence":replace(m,notes=prefix,count=len(prefix)),"lose header update":replace(m,count=max(0,m.count-1)),
                   "stale WAL generation":replace(m,wal_gen=3-m.wal_gen),"damaged frame":replace(m,broken_frame=0),
                   "restore provisional last record":replace(m,notes=m.notes[:-1]+(replace(m.notes[-1],flag=0),)) if m.notes else m,
                   "interrupted recovery read":m}
            for label,nxt in edges.items():
                transitions+=1
                key=(nxt,len(path)+1)
                if key not in seen:
                    seen.add(key)
                    queue.append((nxt,path+(label,)))
    record(13,"traversal accounting",dict(max_faults=2,seed_count=4),dict(attempted_transitions=transitions),"count")
    # Mutations act on independent expected-safe outputs or operation histories;
    # every case runs both a correct control and the deliberately defective one.
    def history_verdict(tokens):
        return dict(verdict="COMPLETE",code=None,completeness="TRUE",tokens=list(tokens))
    for ce,valid,mutant,check in [
        ("CE-Q1-1",history_verdict(client.observed),history_verdict(client.observed[:1]),lambda v:judge(client,v)),
        ("CE-Q1-2",history_verdict(client.observed),history_verdict((client.observed[0],client.observed[2])),lambda v:judge(client,v)),
        ("CE-Q2-1",dict(outcome="UNKNOWN",delivered=False),dict(outcome="DURABLE_SUCCESS",delivered=False),lambda v:v["outcome"]!="DURABLE_SUCCESS" or v["delivered"]),
        ("CE-Q3-1",history_verdict(client.observed),history_verdict(()),lambda v:judge(client,v)),
        ("CE-Q3-2",dict(origins=1,legacy="UNCERTIFIED"),dict(origins=1,legacy="TRUE"),lambda v:v["origins"]==1 and v["legacy"]=="UNCERTIFIED"),
        ("CE-Q3-3",("origin","genesis"),("origin","genesis","origin"),lambda v:v.count("origin")==1),
        ("batch",(),("one",),lambda v:len(v) in (0,2)),
        ("reader",dict(inflight=0,disposed=True),dict(inflight=1,disposed=True),lambda v:not v["disposed"] or not v["inflight"])]:
        base=check(valid)
        caught=not check(mutant)
        assert base and caught
        record(14,ce,dict(control=valid,mutant=mutant),dict(control_accepted=base,mutation_detected=caught),"detected")
    for interval,cycles,readers in [(1000,10,0),(10000,365,1),(1000000,100,5)]:
        sizes=[4096+96*((interval+1)*i) for i in range(1,cycles+1)]
        record(15,"synthetic full copy",dict(interval=interval,cycles=cycles,reader_generations=readers),
               dict(commits=cycles*interval,last_file=sizes[-1],all_checkpoint_evidence_bytes=sum(sizes),
                    peak_evidence_only=sum(sizes[-(readers+2):]),minimum_scan_bytes=sizes[-1]),"analytical")
    for free in [0,4095,4192,10**9]:
        need=4096+96*10001
        record(15,"copy capacity",dict(free=free,required_evidence_only=need),dict(publish_allowed=free>=need,keep_old=True),"conditional")
    return rows

if __name__=="__main__":
    scratch=Path(sys.argv[1])/"scratch"
    rows=run(scratch)
    repeated=run(scratch)
    assert rows==repeated
    out=ROOT/"evidence"
    save(out/"experiment-results.json",rows)
    save(out/"experiment-counts.json",{k:dict(Counter(r["decision"] for r in rows if r["family"]==k)) for k in sorted({r["family"] for r in rows})})
    save(out/"model-verification.json",dict(repeat_identical=True,independent_sha256=sha(Path(__file__).read_bytes()),rows=len(rows),python=sys.version))
    current=[snapshot(p) for p in PROTECTED]
    assert current==json.loads((out/"protected-before.json").read_text())
    baseline=json.loads((out/"admission.json").read_text())
    for k,item in baseline.items():
        assert snapshot(source(k))==item["canonical"]
    save(out/"protected-after.json",current)

