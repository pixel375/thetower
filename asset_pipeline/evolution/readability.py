"""Screen-size comparison: actual rendered silhouettes and grayscale contrast.
Not a substitute for a human readability review. PNG inputs are local generated RGBA8.
"""
import json
import struct
import zlib
from pathlib import Path

def rgba(path):
    raw=path.read_bytes()
    if raw[:8]!=b"\x89PNG\r\n\x1a\n":raise ValueError("PNG signature")
    offset=8; parts=[]; w=h=0
    while offset+12<=len(raw):
        n,tag=struct.unpack_from(">I4s",raw,offset)
        body=raw[offset+8:offset+8+n];offset+=12+n
        if tag==b"IHDR":
            w,h,depth,color,compression,filtering,interlace=struct.unpack(">IIBBBBB",body)
            if (depth,color,compression,filtering,interlace)!=(8,6,0,0,0) or w!=h or w not in (32,64):raise ValueError("Expected generated RGBA8 icon")
        elif tag==b"IDAT":parts.append(body)
        elif tag==b"IEND":break
    stride=w*4
    pixels=zlib.decompress(b"".join(parts))
    if len(pixels)!=(stride+1)*h:raise ValueError("PNG scanline size")
    out=[];prev=[0]*stride
    for y in range(h):
        start=y*(stride+1);kind=pixels[start];line=list(pixels[start+1:start+1+stride])
        for x in range(stride):
            a=line[x-4] if x>=4 else 0;b=prev[x];c=prev[x-4] if x>=4 else 0
            if kind==0:q=0
            elif kind==1:q=a
            elif kind==2:q=b
            elif kind==3:q=(a+b)//2
            elif kind==4:
                p=a+b-c;pa=abs(p-a);pb=abs(p-b);pc=abs(p-c)
                q=a if pa<=pb and pa<=pc else (b if pb<=pc else c)
            else:raise ValueError("PNG filter")
            line[x]=(line[x]+q)&255
        out.extend(tuple(line[i:i+4]) for i in range(0,stride,4));prev=line
    return out

def compare(a,b):
    a,b=rgba(a),rgba(b)
    if len(a)!=len(b):raise ValueError("Icon size mismatch")
    union=changed=0; delta=0.0
    def gray(p):
        l=(.2126*p[0]+.7152*p[1]+.0722*p[2])/255
        return l*(p[3]/255)+.45*(1-p[3]/255)
    for p,q in zip(a,b):
        x,y=p[3]>=128,q[3]>=128
        if x or y:
            union+=1;changed+=x!=y;delta+=abs(gray(p)-gray(q))
    if union==0:raise ValueError("Empty comparison")
    return {"silhouette_xor_fraction":round(changed/union,4),"mean_gray_delta":round(delta/union,4),"union_pixels":union}

def assess(batch,cache_root):
    def baseline(catalog,name):
        root=cache_root/catalog
        key=json.loads((root/"current.json").read_text())["generation"]
        if len(key)!=64 or any(c not in "0123456789abcdef" for c in key):raise ValueError("Bad baseline generation")
        return root/"generations"/key/"previews"/name,key
    tower,tkey=baseline("reference-catalog","ref01_starter_A")
    lumber,lkey=baseline("extraction-catalog","ref02_lumber")
    p=batch/"previews"
    results=[]
    for label,a,b in (
        ("tower starter to mechanical",tower,p/"ref05_tower-mechanical"),
        ("tower mechanical to industrial",p/"ref05_tower-mechanical",p/"ref05_tower-industrial"),
        ("lumber starter to mechanical",lumber,p/"ref05_lumber-mechanical"),
        ("lumber mechanical to industrial",p/"ref05_lumber-mechanical",p/"ref05_lumber-industrial")):
        row={"comparison":label}
        for size in (32,64):row[str(size)]=compare(a/f"icon{size}.png",b/f"icon{size}.png")
        # Objective screening floor only: visible shape change AND tonal change at 64 px.
        # Keep measured 32px results for human review; tiny icons are not the only game scale.
        score=row["64"]
        row["screening_pass"]=score["silhouette_xor_fraction"]>=.07 and score["mean_gray_delta"]>=.045
        print("REF05_READABILITY",json.dumps(row),flush=True)
        results.append(row)
    if not all(r["screening_pass"] for r in results):raise ValueError("Insufficient rendered silhouette/tonal separation")
    return {"schema":1,"baseline_generations":{"tower":tkey,"lumber":lkey},"comparisons":results,
            "human_review_required":True}
