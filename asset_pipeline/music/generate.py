"""Original procedural music sketches, not an approved final soundtrack."""
import argparse, array, hashlib, io, json, math, os, re, subprocess, sys, tempfile, wave
from pathlib import Path

RATE=44100
TAU=math.tau
# slug, BPM, tonic MIDI note, progression (semitones), mood, looping
SPECS=[
 ("settlement-background",76,48,(0,5,7,0),"wood",True),
 ("industrial-settlement-background",92,45,(0,3,5,7),"industrial",True),
 ("advanced-settlement-background",84,50,(0,7,3,5),"ambient",True),
 ("expedition-background",108,45,(0,5,3,7),"march",True),
 ("boss-battle",128,40,(0,1,6,0),"boss",True),
 ("victory",104,48,(0,5,7,0),"victory",False),
 ("defeat",68,45,(0,8,5,0),"defeat",False),
]
def sha(raw):return hashlib.sha256(raw).hexdigest()
def hz(note):return 440*2**((note-69)/12)
def synth(spec):
    slug,bpm,tonic,progression,mood,loop=spec
    beat=60/bpm
    bars=8 if loop else 4
    count=round(bars*4*beat*RATE)
    left=array.array("f",[0])*count
    right=array.array("f",[0])*count
    def voice(start,length,note,gain,pan,kind):
        begin=round(start*beat*RATE)
        n=min(round(length*beat*RATE),count-begin)
        if n<=0:return
        omega=TAU*hz(note)/RATE
        lg=gain*math.sqrt((1-pan)/2);rg=gain*math.sqrt((1+pan)/2)
        attack=max(1,round(min(.045 if kind!="pad" else .24,length*beat*.2)*RATE))
        release=max(1,round(min(.18 if kind!="pad" else .35,length*beat*.35)*RATE))
        for i in range(n):
            a=omega*i
            edge=min(1.,i/attack,(n-1-i)/release)
            if kind=="pad":
                v=(math.sin(a)+.22*math.sin(a*2)+.07*math.sin(a*3))*.78
            elif kind=="bass":
                v=(math.sin(a)+.25*math.sin(a*2))*math.exp(-1.3*i/n)
            elif kind=="drum":
                v=math.sin(a+2*math.sin(a*.51))*math.exp(-7*i/n)
            elif kind=="pluck":
                v=(math.sin(a)+.32*math.sin(a*2)+.12*math.sin(a*3))*math.exp(-3*i/n)
            else:raise ValueError(kind)
            v*=edge
            left[begin+i]+=v*lg
            right[begin+i]+=v*rg
    minor=mood in ("industrial","march","boss","defeat")
    for bar in range(bars):
        base=tonic+progression[bar%4]
        third=3 if minor else 4
        start=bar*4
        for k,note in enumerate((base,base+third,base+7,base+12)):
            voice(start,4,note,.13,(-.50,-.18,.18,.50)[k],"pad")
        pulse=1 if mood in ("industrial","march","boss") else 2
        for b in range(0,4,pulse):
            voice(start+b,.76*pulse,base-12,.22,0,"bass")
            if mood in ("industrial","march","boss"):
                voice(start+b,.32,base-24,.12,0,"drum")
        if mood=="boss":steps=(0,6,7,1,0,7,6,1)
        elif mood=="defeat":steps=(7,third,0,0)
        elif mood=="victory":steps=(0,third,7,12,7,12,14,12)
        elif mood=="wood":steps=(0,7,third,12)
        elif mood=="ambient":steps=(12,7,14,third)
        else:steps=(0,7,third,7,12,7,third,7)
        step=4/len(steps)
        for k,interval in enumerate(steps):
            voice(start+k*step,step*.91,base+12+interval,.16,-.35 if k%2==0 else .35,"pluck")
    # Explicit zero endpoints; short fades avoid discontinuities at loop boundary.
    edge_frames=round(RATE*.025)
    for i in range(edge_frames):
        factor=i/edge_frames
        left[i]*=factor;right[i]*=factor
        left[count-1-i]*=factor;right[count-1-i]*=factor
    peak=max(max(map(abs,left)),max(map(abs,right)))
    assert peak>0
    pcm=array.array("h")
    for l,rr in zip(left,right):
        pcm.append(round(l/peak*14000));pcm.append(round(rr/peak*14000))
    assert pcm[0]==pcm[1]==pcm[-1]==pcm[-2]==0
    assert 300<math.sqrt(sum(x*x for x in pcm)/len(pcm))<12000
    assert max(map(abs,pcm))<=14000
    if sys.byteorder!="little":pcm.byteswap()
    buf=io.BytesIO()
    with wave.open(buf,"wb") as w:
        w.setnchannels(2);w.setsampwidth(2);w.setframerate(RATE);w.writeframes(pcm.tobytes())
    raw=buf.getvalue()
    with wave.open(io.BytesIO(raw),"rb") as w:
        assert (w.getnchannels(),w.getsampwidth(),w.getframerate(),w.getnframes())==(2,2,RATE,count)
    return raw,count
def main():
    p=argparse.ArgumentParser();p.add_argument("--root",type=Path,required=True);p.add_argument("--godot",required=True);p.add_argument("--revision",required=True);a=p.parse_args()
    assert re.fullmatch("[0-9a-f]{40}",a.revision)
    assert len(SPECS)==7 and len({s[0] for s in SPECS})==7
    entries=[];payload={}
    for spec in SPECS:
        slug,bpm,_,_,_,loop=spec
        raw,count=synth(spec);name=slug+".wav";payload[name]=raw
        entries.append(dict(id="audio."+slug+".music",file=name,sha256=sha(raw),sample_rate=RATE,channels=2,frames=count,format="pcm16",loop=loop,bpm=bpm,loop_begin=0,loop_end=count if loop else 0))
    assert len({e["sha256"] for e in entries})==7
    key=sha(json.dumps(entries,sort_keys=True).encode())
    manifest=dict(schema=1,generation=key,tracks=entries)
    a.root.mkdir(parents=True,exist_ok=True);gens=a.root/"generations";gens.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory(dir=a.root,prefix=".stage-") as d:
        work=Path(d);folder=work/"generation";folder.mkdir()
        for name,raw in payload.items():(folder/name).write_bytes(raw)
        (folder/"manifest.json").write_text(json.dumps(manifest,indent=2)+"\n")
        (work/"project.godot").write_text('config_version=5\n[application]\nconfig/name="Tower music validation"\n')
        (work/"probe.gd").write_bytes(Path(__file__).with_name("probe.gd").read_bytes())
        env=dict(os.environ,TOWER_MUSIC_DIR=str(folder),XDG_DATA_HOME=str(work/"data"),XDG_CONFIG_HOME=str(work/"config"),XDG_CACHE_HOME=str(work/"cache"))
        result=subprocess.run([a.godot,"--headless","--path",str(work),"--script","res://probe.gd"],env=env,check=False,timeout=120,capture_output=True,text=True)
        print(result.stdout);print(result.stderr)
        assert result.returncode==0 and "P5_MUSIC_IMPORT_OK count=7 loops=5" in result.stdout and "SCRIPT ERROR" not in result.stderr
        target=gens/key
        if target.exists():
            assert (target/"manifest.json").read_bytes()==(folder/"manifest.json").read_bytes()
            for name,raw in payload.items():assert (target/name).read_bytes()==raw
        else:os.rename(folder,target)
        tmp=work/"current.json";tmp.write_text(json.dumps(dict(manifest,verified_revision=a.revision),indent=2)+"\n");os.replace(tmp,a.root/"current.json")
    print("P5_MUSIC_CATALOG_READY count=7",key)
if __name__=="__main__":main()
