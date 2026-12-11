"""Storage-only campaign. Protected originals are never opened for recovery."""
import argparse
import ctypes as c
import hashlib
import json
import os
import platform
import shutil
import statistics
import struct
import subprocess
import sys
import tempfile
import time
import zipfile
from pathlib import Path

from abi import Engine, Options, check

HERE = Path(__file__).resolve()
ROOT = HERE.parents[1]
ORACLE = json.loads((ROOT/"fixtures/oracle.json").read_bytes())

def digest(data):
    return hashlib.sha256(data).hexdigest()

def family(folder):
    return {p.name:{"sha256":digest(p.read_bytes()),"bytes":p.stat().st_size,"mtime_ns":p.stat().st_mtime_ns} for p in sorted(folder.glob("store*"))}

def opened(e,p,mode):
    opts = Options(c.sizeof(Options),mode=="create",mode.startswith("ro"),16,4096,False,2,mode!="ro-off",False,True)
    db = c.c_void_p()
    rc = e.open_v4(os.fsencode(p.resolve()),c.byref(opts),c.byref(db))
    return rc,db

def write(e,db,num,large=False,commit=True):
    tx=e.txn(db,True)
    e.insert(tx,num,b"A"*12000 if large else None)
    if commit:
        check(e.commit(tx),"commit "+str(num))

def worker(args):
    e=Engine(args.dll)
    start=time.perf_counter_ns()
    rc,db=opened(e,args.path,args.mode)
    us=(time.perf_counter_ns()-start)//1000
    if rc:
        print(json.dumps(dict(open=rc,open_us=us)),flush=True)
        return
    if args.mode=="create":
        write(e,db,10)
        check(e.close(db),"seed close")
        print(json.dumps(dict(ack=[10])))
    elif args.mode=="hold":
        ack=[]
        for n in ORACLE[args.shape][1:]:
            write(e,db,n,n==32)
            ack.append(n)
            print(json.dumps(dict(commit=n)),flush=True)
        if args.shape in ("staged","mixed"):
            write(e,db,999,True,False)
        print(json.dumps(dict(ready=True,ack=ack)),flush=True)
        sys.stdin.read()
    else:
        rows=e.rows(db)
        close=e.close(db)
        print(json.dumps(dict(open=rc,rows=sorted(x[1] for x in rows),ids=rows,close=close,open_us=us)))

def argv(dll,folder,mode,shape="single"):
    return [sys.executable,"-B",str(HERE),"worker",str(dll),str(folder/"store"),mode,shape]

def observe(dll,folder,mode):
    p=subprocess.run(argv(dll,folder,mode),capture_output=True,text=True,timeout=30)
    return json.loads(p.stdout) if p.returncode==0 else dict(exit=p.returncode,stderr=p.stderr[:1000])

def crc32c(raw):
    crc=0xffffffff
    for b in raw:
        crc ^= b
        for _ in range(8):
            crc=(crc>>1)^(0x82f63b78 if crc&1 else 0)
    return crc^0xffffffff

def alter(folder,case):
    wal=folder/"store-wal"
    if case=="absent":
        wal.unlink()
    elif case!="intact":
        raw=bytearray(wal.read_bytes())
        size,count=struct.unpack_from("<IQ",raw,4)
        assert len(raw)>=4096+count*size and count>=1,(len(raw),size,count)
        if case=="half":
            raw=raw[:-size//2]
        elif case=="frame":
            raw=raw[:-size]
        elif case=="count":
            struct.pack_into("<Q",raw,8,count-1)
            struct.pack_into("<I",raw,4092,crc32c(raw[:4092]))
        elif case=="checksum":
            raw[4096+32]^=1
        wal.write_bytes(raw)

def campaign(args):
    os.environ["LATTICE_SYNC_MODE"]="full"
    dll=args.dll.resolve()
    out=args.output.resolve()
    out.mkdir(parents=True,exist_ok=False)
    work=Path(tempfile.mkdtemp(prefix="storage-investigation-",dir=args.scratch))
    report=dict(library=str(dll),library_sha256=digest(dll.read_bytes()),version=Engine(dll).version().decode(),
                platform=platform.platform(),filesystem_path=str(work),receipts={},ownership={},results=[])
    if os.name=="posix":
        report["filesystem"]=subprocess.check_output(["stat","-f","-c","%T",str(work)],text=True).strip()
    with zipfile.ZipFile(out/"inputs.zip","w",zipfile.ZIP_DEFLATED) as archive:
        for shape in ["checkpoint","staged","single","multi","mixed"]:
            base=work/shape
            base.mkdir()
            seed=observe(dll,base,"create")
            assert seed=={"ack":[10]},seed
            receipts=[10]
            if shape!="checkpoint":
                with subprocess.Popen(argv(dll,base,"hold",shape),stdin=subprocess.PIPE,stdout=subprocess.PIPE,stderr=subprocess.PIPE,text=True) as p:
                    try:
                        while True:
                            line=p.stdout.readline()
                            if not line:
                                raise RuntimeError(p.stderr.read())
                            event=json.loads(line)
                            if "commit" in event:
                                receipts.append(event["commit"])
                            elif event.get("ready"):
                                break
                            else:
                                raise RuntimeError(event)
                        report["ownership"][shape]={m:observe(dll,base,m) for m in ["ro","rw"]}
                    finally:
                        p.kill()
                        p.communicate(timeout=15)
            assert receipts==ORACLE[shape]
            report["receipts"][shape]=receipts
            cases=["intact","absent"] if shape=="checkpoint" else ["intact"]
            if shape in ("single","multi"):
                cases += ["half","frame","count","absent","checksum"]
            for case in cases:
                damaged=work/(shape+"-"+case)
                shutil.copytree(base,damaged)
                alter(damaged,case)
                for f in damaged.glob("store*"):
                    archive.write(f,shape+"/"+case+"/"+f.name)
                for mode in ["ro","ro-off","rw"]:
                    trial=work/(shape+"-"+case+"-"+mode)
                    shutil.copytree(damaged,trial)
                    before=family(trial)
                    obs=observe(dll,trial,mode)
                    after=family(trial)
                    repeat=observe(dll,trial,"rw") if mode=="rw" and obs.get("open")==0 else None
                    rows=obs.get("rows")
                    report["results"].append(dict(shape=shape,case=case,mode=mode,expected=receipts,observed=obs,before=before,after=after,
                        matches=rows==receipts,unchanged=before==after,repeat=repeat))
    (out/"results.json").write_text(json.dumps(report,indent=2)+"\n",encoding="utf-8")
    for row in report["results"]:
        print(row["shape"],row["case"],row["mode"],row["expected"],row["observed"],"unchanged",row["unchanged"])
    print("writer-active",report["ownership"])
    print("retained scratch",work)

if __name__=="__main__":
    parser=argparse.ArgumentParser()
    sub=parser.add_subparsers(dest="cmd",required=True)
    w=sub.add_parser("worker")
    for name in ("dll","path"):
        w.add_argument(name,type=Path)
    w.add_argument("mode")
    w.add_argument("shape")
    t=sub.add_parser("run")
    t.add_argument("dll",type=Path)
    t.add_argument("output",type=Path)
    t.add_argument("--scratch",type=Path)
    a=parser.parse_args()
    (worker if a.cmd=="worker" else campaign)(a)
