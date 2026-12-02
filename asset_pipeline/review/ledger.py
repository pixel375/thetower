"""Immutable exact-revision prototype review history; no release approval authority."""
import argparse
import datetime
import fcntl
import hashlib
import json
import os
from pathlib import Path
import re
import tempfile
from audit import audit, require, atomic, read_json

DECISIONS=("prototype-accepted","revise","rejected")

def canonical(obj):
    return json.dumps(obj,sort_keys=True,separators=(",",":"),ensure_ascii=False).encode()

def fingerprint(obj):
    return hashlib.sha256(canonical(obj)).hexdigest()

def identity(row):
    return {key:row[key] for key in ("asset_id","catalog","generation","source_revision","glb_sha256","source_sha256")}

def safe_dir(root,path):
    require(path.is_relative_to(root) and path.resolve()==path,"Unsafe ledger directory")
    path.mkdir(parents=True,exist_ok=True)
    return path

def immutable(path,data):
    raw=canonical(data)+b"\n"
    if path.exists():
        require(not path.is_symlink() and path.read_bytes()==raw,"Immutable record conflict")
        return
    fd,temp=tempfile.mkstemp(prefix=".event-",dir=path.parent)
    try:
        with os.fdopen(fd,"wb") as f:f.write(raw);f.flush();os.fsync(f.fileno())
        os.link(temp,path)
    finally:os.unlink(temp)

def snapshot(root,report):
    # Exclude changing verification revision; snapshot identity follows exact art bytes.
    rows=[{**identity(a),"triangles":a["triangles"],"structural":a["structural"],"release_art_approval":False} for a in report["assets"]]
    data={"schema":1,"assets":rows,"scope":"prototype","release_ready":False}
    key=fingerprint(data)
    directory=safe_dir(root,root/"review"/"history"/"snapshots")
    immutable(directory/(key+".json"),data)
    return key

def validate_event(event):
    require(set(event)=={"schema","identity","decision","reviewer","date_utc","notes","scope","release_art_approval"},"Event schema")
    require(event["schema"]==1 and event["scope"]=="prototype" and event["release_art_approval"] is False,"Invalid review scope")
    require(event["decision"] in DECISIONS,"Invalid decision")
    for key,limit in (("reviewer",100),("notes",2000)):
        require(type(event[key]) is str and 0<len(event[key].strip())<=limit,"Missing/oversized "+key)
    date=datetime.datetime.fromisoformat(event["date_utc"])
    require(date.tzinfo is not None and date.utcoffset()==datetime.timedelta(0),"UTC timestamp required")
    id=event["identity"]
    require(set(id)=={"asset_id","catalog","generation","source_revision","glb_sha256","source_sha256"},"Identity schema")
    require(re.fullmatch(r"ref0[1-5]_[A-Za-z0-9_-]+",id["asset_id"]) is not None,"Invalid asset identity")
    for field,n in (("generation",64),("source_revision",40),("glb_sha256",64),("source_sha256",64)):
        require(re.fullmatch("[0-9a-f]{"+str(n)+"}",id[field]) is not None,"Invalid "+field)

def events(root,directory):
    records=[]
    for p in sorted(directory.glob("*.json")):
        data=read_json(root,p)
        validate_event(data)
        require(p.stem==fingerprint(data),"Event hash mismatch")
        records.append(data)
    return records

def summarize(report,records):
    result=[]
    for a in report["assets"]:
        matches=[e for e in records if e["identity"]==identity(a)]
        # If simultaneous contradictory decisions exist, fail closed as REVIEW_REQUIRED.
        latest=max((e["date_utc"] for e in matches),default=None)
        final=[e for e in matches if e["date_utc"]==latest]
        decision=final[0]["decision"] if final and len({e["decision"] for e in final})==1 else "review-required"
        result.append({**identity(a),"decision":decision,"review_events":len(matches),"release_art_approval":False})
    return {"schema":1,"assets":result,"release_ready":False}

def main():
    p=argparse.ArgumentParser()
    p.add_argument("--root",type=Path,default=Path.home()/"tower-build-cache")
    sub=p.add_subparsers(dest="command",required=True)
    sub.add_parser("snapshot")
    record=sub.add_parser("record")
    record.add_argument("--asset",required=True)
    record.add_argument("--sha256",required=True)
    record.add_argument("--decision",choices=DECISIONS,required=True)
    record.add_argument("--reviewer",required=True)
    record.add_argument("--notes",required=True)
    args=p.parse_args()
    root=args.root.resolve()
    directory=safe_dir(root,root/"review"/"history"/"events")
    lock=directory.parent/"ledger.lock"
    require(not lock.is_symlink(),"Unsafe ledger lock")
    with lock.open("a") as f:
        fcntl.flock(f,fcntl.LOCK_EX)
        report=audit(root)
        key=snapshot(root,report)
        records=events(root,directory)
        if args.command=="record":
            rows=[a for a in report["assets"] if a["asset_id"]==args.asset and a["glb_sha256"]==args.sha256]
            require(len(rows)==1,"Exact current asset ID and SHA-256 required; stale revision refused")
            event={"schema":1,"identity":identity(rows[0]),"decision":args.decision,
                "reviewer":args.reviewer,"date_utc":datetime.datetime.now(datetime.timezone.utc).isoformat(timespec="microseconds"),
                "notes":args.notes,"scope":"prototype","release_art_approval":False}
            validate_event(event)
            immutable(directory/(fingerprint(event)+".json"),event);records.append(event)
        summary=summarize(report,records)
        summary["snapshot"]=key
        atomic(root/"review"/"review-status.json",json.dumps(summary,indent=2)+"\n")
        print("PROTOTYPE_LEDGER_OK count="+str(len(summary["assets"]))+" events="+str(len(records))+" release_ready=false snapshot="+key)

if __name__=="__main__":main()
