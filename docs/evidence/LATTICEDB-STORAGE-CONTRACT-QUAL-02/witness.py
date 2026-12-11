"""Independent byte witness. Layout is an explicit test encoding, not an on-disk implementation."""
from dataclasses import dataclass, replace, asdict
from itertools import product
import struct
from admit import ROOT,save,sha

def crc32c(data):
    crc=0xffffffff
    for byte in data:
        crc^=byte
        for bit in range(8):
            crc=(crc>>1) ^ (0x82f63b78 if crc & 1 else 0)
    return crc ^ 0xffffffff

def record(flag):
    fields=struct.pack(">BB2xIIQQI",0,flag,1,0,1,42,0)
    return fields+struct.pack(">I",crc32c(fields))+bytes(60)

@dataclass(frozen=True)
class Disk:
    data: bytes = b"initial database"
    wal: bytes = b""
    evidence: bytes = b""
    journal: bytes = b"stable journal"

def ids(d):
    return {k:sha(v) for k,v in asdict(d).items()}

def main():
    assert crc32c(b"123456789")==0xe3069283
    writes={}
    disk=Disk()
    volatile={"prepared":False,"B1":False,"B2":False,"B3":False,"generated":False,"delivered":False,"observed":False}
    log=[]
    def event(name,**changes):
        volatile.update(changes)
        log.append(dict(event=name,durable=ids(disk),volatile=dict(volatile)))
    event("prepare and stage WAL",prepared=True)
    writes["wal"]=b"UUID U, generation 1, frame 0, token 42"
    disk=replace(disk,wal=writes["wal"])
    event("WAL reaches persistent media")
    event("B1 returns",B1=True)
    header=b"UUID U, generation 1, count 1".ljust(4096,b"\0")
    writes["evidence"]=header+record(0)
    disk=replace(disk,evidence=writes["evidence"])
    event("provisional evidence reaches persistent media")
    event("B2 returns; save complete evidence member",B2=True)
    saved=disk
    writes["evidence"]=header+record(1)
    event("confirmation generated in memory",generated=True)
    disk=replace(disk,evidence=writes["evidence"])
    event("updated evidence reaches media before B3 returns")
    early=disk
    event("B3 returns",B3=True)
    event("send return value",delivered=True)
    event("caller records successful return",observed=True)
    assert early==disk
    disk=replace(disk,evidence=saved.evidence)
    event("FC-3 restore of only evidence member")
    assert disk==saved and volatile["observed"]
    # Independent materiality: B2 snapshot mandates B=-1 under Â§3/INV-10.
    # No disk predicate can distinguish the two histories. Enumerate permitted
    # responses, including the independent intact-kill progress obligation.
    responses={"complete-empty":[True,False],"complete-with-token":[False,True],"typed-refusal":[False,True]}
    assert not any(all(v) for v in responses.values())
    old,new=record(0),record(1)
    diff=[i for i in range(len(old)) if old[i]!=new[i]]
    cases=[]
    for mask in product((False,True),repeat=len(diff)):
        b=bytearray(old)
        for pos,select in zip(diff,mask):
            if select:
                b[pos]=new[pos]
        valid=crc32c(b[:32])==int.from_bytes(b[32:36],"big")
        cases.append(dict(new_bytes=[p for p,t in zip(diff,mask) if t],flag=b[1],valid=valid))
    assert sum(r["valid"] for r in cases)==2
    save(ROOT/"evidence/byte-witness.json",dict(record_size=len(old),test_vector="e3069283",synthetic_layout=">BB2xIIQQI + CRC32C + 60 padding bytes",
            old_hex=old.hex(),new_hex=new.hex(),events=log,intact=ids(saved),restored=ids(disk),
            equal=saved==disk,legal_responses_intact_and_restored=responses,byte_masks=cases))
if __name__=="__main__":
    main()

