"""FEAS-01 finite lifecycle experiments. All material writes target the supplied evidence path."""
from collections import Counter
from dataclasses import asdict, dataclass, replace
from hashlib import sha256
from itertools import product
from pathlib import Path
import json
import sys


def digest(obj):
    return sha256(json.dumps(obj, separators=(",", ":")).encode("utf-8")).hexdigest()


@dataclass(frozen=True)
class Root:
    epoch: int
    end_digest: str


@dataclass(frozen=True)
class Family:
    old_image: tuple | None
    old_wal: tuple | None
    new_image: tuple | None
    new_wal: tuple | None
    root: Root
    reader_pin: bool = False


LEDGER = (("kA", "set=x"), ("kB", "set=y"))  # independent success receipts, payloads and order
PRIOR = (("kA", "set=x"),)  # preserved snapshot after A; before B
START = Family(PRIOR, (("kB", "set=y"),), None, None, Root(0, digest(LEDGER)))
PAST = Family(PRIOR, (), None, None, Root(0, digest(PRIOR)))


def view(family):
    """Uses current root and file contents alone, with an explicit atomic-root assumption."""
    if family.root.epoch == 0:
        image, wal = family.old_image, family.old_wal
    else:
        image, wal = family.new_image, family.new_wal
    if image is None or wal is None or digest(image + wal) != family.root.end_digest:
        return "REFUSED", ()
    return "COMPLETE", image + wal


def step(family):
    """One authorized persistence operation. Interrupted restarts rediscover the next step."""
    verdict, tokens = view(family)
    if verdict == "REFUSED":
        return family, "refuse before write"
    if family.root.epoch == 0:
        if family.new_image != tokens:
            return replace(family, new_image=tokens), "persist new image and token table"
        if family.new_wal != ():
            return replace(family, new_wal=()), "persist empty new WAL"
        return replace(family, root=Root(1, digest(tokens))), "atomic conditional root publication"
    if family.reader_pin:
        return family, "wait for old reader to drain"
    if family.old_wal is not None:
        return replace(family, old_wal=None), "retire old WAL"
    if family.old_image is not None:
        return replace(family, old_image=None), "retire old image"
    return family, "already settled"


def advance(state, limit):
    actual = []
    for _ in range(limit):
        fresh, op = step(state)
        actual.append(op)
        if fresh == state:
            break
        state = fresh
    return state, actual


def reader_safe(state):
    if not state.reader_pin:
        return True
    return (state.old_image is not None and state.old_wal is not None and
            state.old_image + state.old_wal == LEDGER)


def checkpoint(put):
    for pin, cut in product((False, True), range(6)):
        current, initial = advance(replace(START, reader_pin=pin), cut)
        for mutation in ("ordinary crash", "restore old WAL", "restore new image",
                         "restore root", "restore root and old WAL"):
            restored = current
            if "root" in mutation:
                restored = replace(restored, root=PAST.root)
            if "old WAL" in mutation:
                restored = replace(restored, old_wal=PAST.old_wal)
            if mutation == "restore new image":
                restored = replace(restored, new_image=PAST.new_image)
            verdict, outcome = view(restored)
            # Progress for ordinary crash. A restoration may refuse or return the entire client prefix.
            expected = ["COMPLETE exact A,B"] if mutation == "ordinary crash" else ["COMPLETE exact A,B","REFUSED"]
            allowed = (verdict == "COMPLETE" and outcome == LEDGER or
                       verdict == "REFUSED" and mutation != "ordinary crash")
            # Reader pin guarantees apply to GC by the engine. External member replacement
            # while open is a separate capability; never silently score it as safe.
            ordinary_lease_safe = reader_safe(current)
            put(11, mutation, {"cut":cut,"pin":pin,"durable":asdict(restored),"successes":LEDGER,
                              "protect_root": "root" not in mutation},
                initial + ["process terminated", mutation, "inspect"],
                expected, {"verdict":verdict,"history":outcome,"GC_respects_pin":ordinary_lease_safe},
                "within-conditional-guarantee" if allowed and ordinary_lease_safe else "counterexample")
    # Concrete invalid reclamation with a reader holding G0; the new authority is already valid.
    s, work = advance(replace(START, reader_pin=True), 3)
    bad = replace(s, old_wal=None)
    put(11,"GC ignores live pin",asdict(s),work+["expire reader lease","unlink old WAL","resume reader"],
        {"reader_safe":True},{"reader_safe":reader_safe(bad),"new_open":view(bad)},"counterexample")


def recover(put):
    for first, second, pin, fault in product(range(6), range(6), (False,True),
                                             ("none","stale current old WAL","remove prepared new image")):
        s, trace1 = advance(replace(START, reader_pin=pin), first)
        if fault == "stale current old WAL":
            s=replace(s, old_wal=())
        if fault == "remove prepared new image":
            s=replace(s, new_image=None)
        before=s
        mid, trace2=advance(s, second)
        after, trace3=advance(mid,6)
        final, trace4=advance(after,6)
        v,h = view(final)
        if v=="REFUSED":
            ok = fault != "none" and final==before
        else:
            ok = h==LEDGER and final.root==Root(1,digest(LEDGER)) and final==after
        if pin and fault=="none":
            ok=ok and reader_safe(final)
        put(12,"two writable-recovery interruptions",{"first":first,"second":second,"reader_pin":pin,"fault":fault,"ledger":LEDGER},
            trace1+["terminate",fault]+trace2+["terminate"]+trace3+["recover again"]+trace4,
            {"prefix":LEDGER,"or_refuse_before_write":fault!="none","settled_repeat_equal":True},
            {"first_restart":asdict(before),"second_restart":asdict(mid),"final":asdict(final),"verdict":v,
             "history":h,"repeat_equal":after==final}, "within-conditional-guarantee" if ok else "counterexample")


def submit(table, key, op, poisoned=False, expired=frozenset()):
    if poisoned: return table, "POISONED"
    if key in expired: return table, "TOKEN_UNRESOLVED"
    for old_key, old_op in table:
        if old_key==key:
            return table, "COMMITTED" if op==old_op else "IDENTITY_CONFLICT"
    return table+((key,op),), "COMMITTED"


def query(table,key,expired):
    if key in expired: return "TOKEN_UNRESOLVED"
    return "COMMITTED" if key in dict(table) else "ABSENT_ON_FRESH_AUTHORITY"


def retry(put):
    for durable,returned,observed in [(False,False,False),(True,False,False),(True,True,False),(True,True,True)]:
        for maintenance,variant in product(("none","checkpoint","expired","forget index"),("same","conflicting")):
            table=(("K","write A"),) if durable else ()
            events=["issue K, write A", "decision persisted" if durable else "killed before publication",
                    "engine returned" if returned else "no return","caller observed" if observed else "reply unknown"]
            poisoned=(not observed)
            _,guard=submit(table,"K","write A",poisoned)
            expired=frozenset()
            logical=tuple(table)
            if maintenance=="checkpoint":
                table=tuple((key,value) for key,value in dict(table).items())
            if maintenance=="expired" and durable:
                expired=frozenset(["K"])
                table=()
            if maintenance=="forget index":
                table=()
            pre=[query(table,"K",expired) for _ in range(2)]
            other=query(table,"unissued",expired)
            value="write A" if variant=="same" else "write B"
            post,result=submit(table,"K",value,expired=expired)
            # Apply graph payload iff new request actually added an index entry.
            applied=logical + post[len(table):]
            expected_result=("TOKEN_UNRESOLVED" if maintenance=="expired" and durable else
                             "IDENTITY_CONFLICT" if durable and variant=="conflicting" else "COMMITTED")
            expected_history=(("K","write A"),) if durable else (("K",value),)
            expected_query = ("TOKEN_UNRESOLVED" if maintenance=="expired" and durable else
                              "COMMITTED" if durable else "ABSENT_ON_FRESH_AUTHORITY")
            expected_guard = "POISONED" if not observed else "COMMITTED"
            correct = (applied==expected_history and result==expected_result
                       and pre==[expected_query,expected_query] and other=="ABSENT_ON_FRESH_AUTHORITY"
                       and guard==expected_guard)
            put(13,"retry "+variant,dict(durable=durable,returned=returned,observed=observed,maintenance=maintenance),
                events+[maintenance,"try existing writer","fresh inspection and repeat query","retry K"],
                {"result":expected_result,"applied":expected_history,"queries":[expected_query]*2,
                 "unknown_key":"ABSENT_ON_FRESH_AUTHORITY","original_handle":expected_guard},
                dict(result=result,history=applied,original_handle=guard,queries=pre,unknown_key=other),
                "within-conditional-guarantee" if correct else "counterexample")


def migration(put):
    # Input bytes can be equally valid with and without hidden historical suffix B.
    disk_legacy=("legacy-A",)
    for past,valid,cut,changed,repeat in product((disk_legacy,disk_legacy+("legacy-B",)), (False,True),
                                                 range(5), (False,True), (False,True)):
        expected_new=("new-C",) if valid and cut>=4 else ()
        source=disk_legacy
        # This journal has distinct origin, genesis and activation. Uncertified
        # origin is pinned by digest. New transactions are scoped after activation.
        origin=digest(disk_legacy) if valid and cut>=1 else None
        genesis=bool(origin and cut>=2)
        active=bool(genesis and cut>=3)
        new=("new-C",) if active and cut==4 else ()
        if changed: source=("different-legacy",)
        def inspect():
            if not valid or (origin is not None and digest(source)!=origin):
                return {"view":"REFUSED","legacy":"UNCERTIFIED","new":()}
            return {"view":"V4_SUFFIX" if active else "LEGACY_ONLY","legacy":"UNCERTIFIED","new":new}
        before=inspect()
        # Explicit resume of interrupted migration; it may establish a new
        # generation, but cannot create a new application transaction.
        if repeat and before["view"]!="REFUSED":
            if origin is None: origin=digest(source)
            genesis=True
            active=True
        after=inspect()
        controls=after["view"]=="REFUSED" or (after["legacy"]=="UNCERTIFIED" and after["new"]==expected_new)
        put(14,"interrupted migration",dict(original_history=past,valid=valid,cut=cut,replace_source=changed,restart=repeat),
            ["validate v3","pin origin","persist genesis","activate","new v4 commit"][:cut+1]+["crash","inspect","resume if requested"],
            {"legacy_certification":False,"certified_new_tokens":expected_new,"refusal_permitted_on_damage":True},
            {"first":before,"after":after,"origin":origin},"within-conditional-guarantee" if controls else "counterexample")
    for mark in ("certify validated legacy","permit two distinct origins"):
        origins=("A","B") if mark.startswith("permit") else ("A",)
        complete=mark.startswith("certify")
        put(14,mark,{"actual_legacy":["A","B"],"recovered_legacy":["A"]},
            ["validate intact prefix","interrupt origin creation",mark],
            {"legacy_complete":False,"origin_count":1},{"legacy_complete":complete,"origin_count":len(origins)},"counterexample")


def cost(put):
    # All numerical parameters are hypothetical engineering units except the
    # historical F1 evidence record (96 bytes). Costs count abstract app IO.
    for family,batch,n,txns,interval in product(range(1,8),(1,32),(3,),(1000,100000),(1000,)):
        groups=(txns+batch-1)//batch
        record=96
        block=4096
        checkpoints=txns//interval
        payload=txns*block
        # Metadata groups bind ordered payload/token identities by digest;
        # token-index updates and storage controller amplification excluded.
        if family==1:
            authority=2*record*groups
            local_sync=3*groups
            dependency_rounds=3
            external=0
            cp=sum((record*(min(txns,i*interval)+i)+block) for i in range(1,checkpoints+1)) if batch==1 else sum((record*((min(txns,i*interval)+batch-1)//batch+i)+block) for i in range(1,checkpoints+1))
        elif family in (2,3):
            members=2 if family==2 else n
            authority=members*record*groups
            local_sync=(1+members)*groups
            dependency_rounds=2
            external=0
            cp=members*block*checkpoints
        elif family==4:
            authority=block*groups
            local_sync=2*groups
            dependency_rounds=2
            external=0
            cp=block*checkpoints
        elif family==5:
            authority=record*groups  # network request payload, accounted separately
            local_sync=groups
            dependency_rounds=2
            external=groups
            cp=record*checkpoints
        elif family==6:
            authority=record*groups
            local_sync=groups
            dependency_rounds=1
            external=0
            cp=block*checkpoints
        else:
            authority=record*groups
            local_sync=groups
            dependency_rounds=1
            external=0
            cp=block*checkpoints
        local_authority=0 if family==5 else authority
        variant="ALT-F7b" if family==7 else f"ALT-F{family}"
        put(15,variant,dict(txns=txns,groups=groups,batch_max=batch,block_B=block,marker_B=record,checkpoint_interval=interval),
            ["aggregate logical byte writes per group","sum checkpoint authority component"],
            {"derivation":"D-F13 illustrative schedule; unit B and successful flush calls"},
            dict(payload_B=payload,local_metadata_B=local_authority,external_marker_B=authority if family==5 else 0,
                 local_flush_calls=local_sync,external_durable_operations=external,serial_durability_rounds_per_group=dependency_rounds,
                 checkpoint_authority_B=cp,logical_write_amplification_excluding_checkpoint=(payload+local_authority)/payload),
            "analytical-estimate")
        if family==7:
            local_B=2*(payload+record*groups)
            put(15,"ALT-F7a",dict(txns=txns,groups=groups,batch_max=batch,block_B=block,marker_B=record,
                                  checkpoint_interval=interval),
                ["append complete transaction group to first image","repeat in second image","wait for both"],
                {"derivation":"D-F13 two independent self-contained append images, each record binds payload"},
                dict(payload_B=2*payload,local_metadata_B=2*record*groups,external_marker_B=0,
                     local_flush_calls=2*groups,external_durable_operations=0,serial_durability_rounds_per_group=2,
                     checkpoint_authority_B=2*block*checkpoints,
                     logical_write_amplification_excluding_checkpoint=local_B/payload),"analytical-estimate")


def main():
    rows=[]
    def put(num,case,fixture,trace,expected,observed,decision):
        rows.append(dict(family=f"E-F{num:02}",case=case,fixture=fixture,trace=trace,expected=expected,observed=observed,decision=decision))
    for experiment in (checkpoint,recover,retry,migration,cost): experiment(put)
    counts={f:E for f in sorted({r["family"] for r in rows})
            if (E:=dict(Counter(r["decision"] for r in rows if r["family"]==f)))}
    result=dict(schema="lifecycle-feas-01/1",command="python -B lifecycle.py <output-directory>",
                bounds="Two acknowledged v4 tokens, two generations, one pinned reader, up to two restarts; migration adds one v4 token. Deterministic products, no symmetry reduction.",
                counts=counts,rows=rows)
    out=Path(sys.argv[1])
    out.mkdir(parents=True,exist_ok=True)
    (out/"lifecycle.json").write_text(json.dumps(result,ensure_ascii=False,indent=2)+"\n",encoding="utf-8",newline="\n")


if __name__=="__main__":
    main()

