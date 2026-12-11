"""FEAS-01 core: enumerate cut histories, quotient by observations, intersect independent permissions."""
import json
import sys
from collections import Counter, defaultdict
from dataclasses import dataclass, field, asdict
from hashlib import sha256
from itertools import combinations, product
from pathlib import Path


EMPTY, INCLUDE, REFUSE = "complete:[]", "complete:[T]", "refuse:-21"
UNFINISHED = ["unknown/incomplete", "request external evidence"]
SEMANTICS = ["recorded", "caller-exact", "durable-exact", "pending-choice", "receipt-exact"]
# Member versions are immutable atoms. Equal versions denote identical member bytes.
# A prepared WAL carries a whole T payload. Valid witness images bind T and its payload digest.
# M and C combine an immutable data root and payload in one member.
ARCH = {
    "F1": dict(members=["data","wal","evidence","journal"],writes=[("wal","P"),("evidence","U"),("evidence","Y")],threshold=1),
    "F2": dict(members=["data","wal","a","b","journal"],writes=[("wal","P"),("a","Y"),("b","Y")],threshold=1),
    "F3": dict(members=["data","wal","a","b","c","journal"],writes=[("wal","P"),("a","Y"),("b","Y"),("c","Y")],threshold=2),
    "F4": dict(members=["root","aux"],writes=[("root","M"),("root","C")],threshold=1),
    "F5": dict(members=["data","wal","local","trusted"],writes=[("wal","P"),("local","U"),("trusted","Y")],threshold=1),
    "F6": dict(members=["data","wal"],writes=[("wal","P"),("wal","C")],threshold=1),
    "F7": dict(members=["copy0","copy1","aux"],writes=[("copy0","C"),("copy1","C")],threshold=1),
}
# F7 holds two complete versions, including payload. F5's trusted service is external
# to the FC-3 family and is excluded explicitly from local restoration in that profile.


@dataclass
class State:
    logical: list = field(default_factory=list)
    decision_intent: bool = False
    actual_commit: bool = False
    engine_responses: list = field(default_factory=list)
    caller_observed: list = field(default_factory=list)
    caller_persisted: list = field(default_factory=list)
    pending: dict = field(default_factory=dict)
    durable: dict = field(default_factory=dict)
    snapshots: dict = field(default_factory=dict)
    barriers_completed: list = field(default_factory=list)
    pending_barrier: str = ""
    published: int = 0


def histories():
    paths, observations = {}, []
    edges=Counter()
    for arch,spec in ARCH.items():
        members=spec["members"]
        for early in product([False,True],repeat=len(spec["writes"])):
            # Enumeration covers either writeback before invocation or writeback during
            # invocation. Writes to separate members are issued strictly in program order.
            s=State(durable={k:"0" for k in members},snapshots={k:["0"] for k in members})
            events=[]
            def tick(event):
                events.append(event)
                edges["event transitions"]+=1
                path=arch+"|"+"|".join(events)
                if path in paths:
                    return
                pid=len(paths)
                paths[path]={"id":pid,"arch":arch,"events":events.copy(),"before_crash":asdict(s)}
                # Termination discards pending writes and volatile response/barrier state.
                edges["crash transitions"]+=1
                snapshots=[(k,v) for k in members if k!="trusted" for v in s.snapshots[k] if v!=s.durable[k]]
                # At most one member restoration per history; faults never invent a
                # checksum, time-travel to a future snapshot, or modify the caller ledger.
                for restore in [None]+snapshots:
                    visible=s.durable.copy()
                    if restore:
                        visible[restore[0]]=restore[1]
                        edges["restore transitions"]+=1
                    observations.append(dict(id=len(observations),cut=pid,restore=restore,visible=visible))
            tick("initial")
            s.logical.append("T")
            tick("receive T")
            tick("stage T")
            tick("prepare T")
            s.decision_intent=True
            tick("establish intent to commit")
            for i,(k,v) in enumerate(spec["writes"]):
                barrier=f"B{i+1}"
                s.pending[k]=v
                tick(f"issue {k}={v}")
                def persist():
                    s.durable[k]=s.pending.pop(k)
                    s.snapshots[k].append(v)
                    if v in ("Y","C"):
                        s.published+=1
                        if s.published>=spec["threshold"]:
                            s.actual_commit=True
                    tick(f"persist {k}={v}")
                if early[i]:
                    persist()
                s.pending_barrier=barrier
                tick("invoke "+barrier)
                if not early[i]:
                    persist()
                s.pending_barrier=""
                s.barriers_completed.append(barrier)
                tick("return "+barrier)
            for phase in ["initiated","returned"]:
                s.engine_responses.append(phase)
                tick("engine success "+phase)
            s.caller_observed.append("T")
            tick("caller observes success")
            s.caller_persisted.append("T")
            tick("caller persists receipt")
    return list(paths.values()),observations,dict(edges)


def image_has_payload(visible):
    return any(v in ("P","C","M") for v in visible.values())


def allowed(state,h,sem):
    # Oracle reads pre-crash facts independently from the recovery view. A lost
    # payload may make INCLUSION physically unavailable, but can never lower the
    # history frontier. Integrity faults allow a typed refusal. Intact progress
    # requires a terminal complete result.
    received=bool(state["caller_observed"])
    decided=state["actual_commit"]
    if sem=="caller-exact":
        permitted={INCLUDE if received else EMPTY}
    elif sem=="receipt-exact":
        permitted={INCLUDE if state["caller_persisted"] else EMPTY}
        if received: permitted.discard(EMPTY)
    elif sem=="pending-choice":
        # Explicit amendment: under a fault a positively published pending operation
        # can be completed/aborted during recovery before success was observed.
        # Intact execution honors the selected persisted-decision definition.
        if received or (decided and not h["restore"]):
            permitted={INCLUDE}
        elif decided or state["published"]:
            permitted={EMPTY,INCLUDE} if h["restore"] else {EMPTY}
        else:
            permitted={EMPTY}
    else:
        # 'recorded' is F1's positive flag; durable-exact uses each arch's
        # declared persistence crossing. In both profiles completed history is
        # measured BEFORE external member replacement.
        permitted={INCLUDE if decided else EMPTY}
    if not image_has_payload(h["visible"]):
        permitted.discard(INCLUDE)
    if h["restore"]:
        permitted.add(REFUSE)
    return permitted


def policy(view,arch,name):
    positives=sum(v in ("Y","C") for v in view.values())
    if name=="unanimity":
        n={"F2":2,"F3":3,"F7":2}[arch]
        if 0<positives<n:
            return REFUSE
    if name=="trusted":
        if view["trusted"]=="offline":
            return REFUSE
        positive=view["trusted"]=="Y"
    elif name=="quorum":
        positive=positives>=ARCH[arch]["threshold"]
    else:
        positive=bool(positives)
    if not positive:
        return EMPTY
    return INCLUDE if image_has_payload(view) else REFUSE


def analyse(name,selected,cuts,sem,algos=(),external_receipt=False,offline=False):
    groups=defaultdict(list)
    for h in selected:
        state=cuts[h["cut"]]["before_crash"]
        view=h["visible"].copy()
        if offline: view["trusted"]="offline"
        if external_receipt: view["client-receipt"]=bool(state["caller_persisted"])
        groups[tuple(view.items())].append(h)
    results=[]
    for key,group in groups.items():
        view=dict(key)
        perms={}; policy_errors=defaultdict(list)
        members=[]
        for h in group:
            cut=cuts[h["cut"]]
            choices=allowed(cut["before_crash"],h,sem)
            members.append(h["id"])
            length=len(cut["events"])+bool(h["restore"])
            frozen=tuple(sorted(choices))
            if frozen not in perms or length<perms[frozen][0]:
                perms[frozen]=(length,h["id"])
            for algo in algos:
                answer=policy(view,cut["arch"],algo)
                if answer not in choices: policy_errors[algo].append(h["id"])
        intersection=sorted(set.intersection(*(set(p) for p in perms)))
        witness=[]
        if not intersection:
            # Smallest number of distinct histories proving an empty intersection;
            # among ties minimize total trace length, keeping one shortest per permission.
            for size in range(1,len(perms)+1):
                candidates=[combo for combo in combinations(perms,size) if not set.intersection(*(set(k) for k in combo))]
                if candidates:
                    best=min(candidates,key=lambda c:sum(perms[k][0] for k in c))
                    witness=[perms[k][1] for k in best]
                    break
        results.append(dict(view=view,histories=members,permission_samples=[dict(allowed=k,history=v[1]) for k,v in perms.items()],
                            intersection=intersection,minimal_conflict=witness,
                            responses={a:policy(view,cuts[group[0]["cut"]]["arch"],a) for a in algos},policy_errors=dict(policy_errors)))
    return dict(name=name,semantics=sem,histories=len(selected),classes=len(results),
                empty_classes=sum(not g["intersection"] for g in results),results=results)


def controls(samples,cuts,witness):
    a,b=witness
    def score(i,response):
        return response in allowed(cuts[samples[i]["cut"]]["before_crash"],samples[i],"recorded")
    rows=[]
    def test(name,expected,actual,scorer,baseline,trace):
        accepted=scorer(actual)
        good=scorer(baseline)
        rows.append(dict(name=name,expected=expected,observed=actual,valid_control=baseline,control_accepted=good,
                         mutant_accepted=accepted,detected=good and not accepted,trace=trace))
    def local_projection(view):
        return INCLUDE if view["evidence"]=="Y" else EMPTY
    for label,i,weak,control in [
        ("omit returned success",b,lambda view: EMPTY,REFUSE),
        ("include provisional",a,lambda view: INCLUDE if view["evidence"] in ("U","Y") else EMPTY,EMPTY),
        ("valid CRC means fresh",b,lambda view:local_projection(view) if view["evidence"] in ("0","U","Y") else REFUSE,REFUSE),
        ("accept old authority as current",b,local_projection,REFUSE),
        ("derive inclusion from one record",a,lambda view:INCLUDE if view["evidence"]!="0" else EMPTY,EMPTY),
        ("refuse every provisional state",a,lambda view:REFUSE if view["evidence"]=="U" else local_projection(view),EMPTY)]:
        mut=weak(samples[i]["visible"])
        test(label,sorted(allowed(cuts[samples[i]["cut"]]["before_crash"],samples[i],"recorded")),mut,
             lambda ans:score(i,ans),control,[i])
    # Interrupted generation publication must retain one pinned authority for a
    # previously successful T. Dropping the old authority before activation
    # leaves no way to satisfy an intact crash with required payload.
    def retire(generations):
        return [g for g in generations if g!="old-active"]
    test("retire sole generation before handoff",["old-active","new-active"],retire(["old-active"]),lambda active:bool(active),
         ["old-active"],["T observed","stage generation","retire old","crash before activate"])
    test("persistent write before verdict",[],["create journal"],lambda log:not log,[],
         ["open","create journal","refuse"])
    def defective_oracle(i,answer):
        return answer==(INCLUDE if samples[i]["visible"]["evidence"]=="Y" else EMPTY)
    test("oracle derives history from survivor",False,defective_oracle(b,EMPTY),lambda acceptance:acceptance is False,
         score(b,EMPTY),[b,"evaluate empty success against intentionally false frontier"])
    # Model the bookkeeping bug: the coordinator receives a weak result but
    # passes the strong result to the scorer. Audit binds the exact operand.
    def instrument(computed,passed):
        return dict(computed=computed,scored=passed,accepted=score(b,passed))
    test("compute mutation then score ordinary result",{"same_operand":True,"mutant_accepted":False},
         instrument(EMPTY,REFUSE),lambda r:r["computed"]==r["scored"] and not r["accepted"],
         instrument(EMPTY,EMPTY),[b,"compute weak empty","substitute strong refusal before scoring"])
    return rows


def core():
    cuts,hs,edges=histories()
    def subset(arch,kind="all"):
        return [h for h in hs if cuts[h["cut"]]["arch"]==arch and (kind=="all" or (kind=="intact")== (h["restore"] is None))]
    def first(arch,predicate):
        return min((h for h in subset(arch) if predicate(cuts[h["cut"]],h)),key=lambda h:len(cuts[h["cut"]]["events"]))
    a=first("F1",lambda c,h: not h["restore"] and c["events"][-1]=="return B2")
    b=first("F1",lambda c,h: c["events"][-1]=="caller observes success" and h["restore"]==("evidence","U"))
    assert a["visible"]==b["visible"]
    pair=[a["id"],b["id"]]
    ex={}
    analyses={}
    def add(family,name,arch,mode,sem,algos=(),members=None,**options):
        inputs=members if members is not None else subset(arch,mode)
        analyses[name]=analyse(name,inputs,cuts,sem,algos,**options)
        ex.setdefault(family,[]).append(name)
    add("E-F01","Q2-F01 pair","F1","all","recorded",members=[a,b])
    # Explicit serialized member witness: authentic B2/B3 images differ only
    # in the evidence marker. SHA256 records equality; never used as freshness.
    wire={"T":"txn-17: debit 4","0":"initial","P":"T17-payload","U":"count=1;gen=1;T17;flag=0","Y":"count=1;gen=1;T17;flag=1"}
    def bytes_image(h):
        return {k:(k+":"+wire[v]).encode().hex() for k,v in h["visible"].items()}
    assert bytes_image(a)==bytes_image(b)
    add("E-F02","full F1 class conflict","F1","all","recorded")
    for sem in SEMANTICS:
        add("E-F03","intact "+sem,"F1","intact",sem,external_receipt=sem=="receipt-exact")
    for arch in ARCH:
        add("E-F04","all intact cuts "+arch,arch,"intact","durable-exact")
        add("E-F05","only replacement "+arch,arch,"restored","durable-exact")
        add("E-F06","intact plus crash and restore "+arch,arch,"all","durable-exact")
    for fam,arch,strategies in [("E-F07","F2",("unanimity","max")),("E-F08","F3",("unanimity","quorum","max")),
                                ("E-F09","F4",("max",)),("E-F10","F5",("trusted",))]:
        for sem in ("durable-exact","pending-choice"):
            add(fam,arch+" under "+sem,arch,"all",sem,strategies)
    add("E-F10","unavailable external service","F5","all","durable-exact",("trusted",),offline=True)
    for n in range(1,6):
        # Post-ack fault-only lower bound for independently stale positive witnesses.
        # No rule inferred from this experiment for publication cuts; those are separate.
        for f in range(n+1):
            good=tuple(1 for _ in range(n))
            views={tuple(0 if i in lost else v for i,v in enumerate(good)) for k in range(f+1) for lost in combinations(range(n),k)}
            absent=tuple(0 for _ in range(n))
            ex.setdefault("E-F17",[]).append(dict(n=n,max_restores=f,positive_views=sorted(views),unused_view=absent,separable=absent not in views))
    for arch in ARCH:
        add("E-F18",arch+" exact cross comparison",arch,"all","durable-exact",("trusted",) if arch=="F5" else ("quorum",))
        if arch=="F6":
            add("E-F18","F6 coordinated backups only",arch,"intact","durable-exact",("max",))
        if arch in ("F2","F7"):
            add("E-F18",arch+" pending cross comparison",arch,"all","pending-choice",("max",))
    muts=controls(hs,cuts,pair)
    ex["E-F16"]=[r["name"] for r in muts]
    gates=dict(negative_controls_all_detected=all(r["detected"] for r in muts),expected_negative_controls=len(muts)==10,
               decisive_pair_equal=a["visible"]==b["visible"],decisive_intersection_empty=analyses["Q2-F01 pair"]["empty_classes"]==1)
    return dict(schema=1,bounds=dict(tokens=1,crashes_per_history=1,single_member_restores_after_cut=1,
            max_local_witnesses_on_publication_path=3,max_members_post_ack_lower_bound=5,random_seed=None,
            exclusion="fixed serialized writer and publication order, whole valid member snapshots, no byte tears, no restore from a future or alternate timeline",
            sharing="prefixes deduplicated by architecture and event sequence; histories with distinct invisible event orders retained; named witnesses not permuted",
            edges=edges),architectures=ARCH,cuts=cuts,histories=hs,classes=analyses,experiments=ex,mutations=muts,gates=gates,
            decisive=dict(histories=pair,synthetic_member_bytes=bytes_image(a),second_synthetic_member_bytes=bytes_image(b),
                          image_sha256=sha256(json.dumps(bytes_image(a),sort_keys=True).encode()).hexdigest(),
                          outcomes=[dict(outcome=x,A=x in allowed(cuts[a["cut"]]["before_crash"],a,"recorded"),B=x in allowed(cuts[b["cut"]]["before_crash"],b,"recorded")) for x in [EMPTY,INCLUDE,REFUSE,*UNFINISHED]]))


if __name__=="__main__":
    dest=Path(sys.argv[1])
    dest.mkdir(parents=True,exist_ok=True)
    report=core()
    (dest/"core.json").write_text(json.dumps(report,separators=(",",":"))+"\n",encoding="utf-8",newline="\n")
    print(json.dumps(dict(gates=report["gates"],cuts=len(report["cuts"]),histories=len(report["histories"]),
                          classes={k:v["empty_classes"] for k,v in report["classes"].items()})))
    if not all(report["gates"].values()):
        raise SystemExit(1)

