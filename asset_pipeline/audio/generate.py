"""Original deterministic prototype sound cues, no external samples or dependencies."""
import argparse, hashlib, io, json, math, os, random, re, struct, subprocess, tempfile, wave
from pathlib import Path

RATE=44100
TAU=math.tau
# slug, family, seconds, fundamental Hz, secondary parameter
SPECS=[
 ("arrow-firing","swish",.24,880,0),
 ("cannon-firing","impact",.66,76,.70),
 ("machine-gun-firing","impact",.13,145,.85),
 ("rocket-launching","swish",.72,210,1),
 ("sniper-firing","impact",.31,105,.44),
 ("electrical-attacks","electric",.34,170,0),
 ("laser-attacks","laser",.28,830,0),
 ("explosions","impact",.94,52,.85),
 ("boss-arrival","chime",1.45,110,0),
 ("boss-defeat","chime",1.15,165,1),
 ("hq-damage","impact",.40,89,.32),
 ("hq-destruction","impact",1.65,41,.62),
 ("wave-completion","chime",.65,330,1),
 ("expedition-victory","chime",1.55,392,1),
 ("expedition-defeat","chime",1.30,196,0),
 ("button-interaction","click",.07,1150,0),
 ("selection","click",.12,660,0),
 ("confirmation","chime",.31,523.25,1),
 ("error","chime",.35,220,0),
 ("chest-opening","sparkle",.82,440,1),
]
def sha(raw):return hashlib.sha256(raw).hexdigest()
def synth(spec):
    slug,kind,duration,freq,shape=spec
    rng=random.Random(int(sha(slug.encode())[:16],16))
    count=round(RATE*duration); data=[]; smooth=0.;phase=0.
    for i in range(count):
        t=i/RATE;u=i/count
        noise=rng.uniform(-1,1);smooth=.94*smooth+.06*noise
        if kind=="impact":
            phase+=TAU*freq*(1.7-1.15*u)/RATE
            body=math.sin(phase)*math.exp(-6*u)
            crack=(noise-smooth)*math.exp(-35*u)
            rumble=smooth*math.exp(-3.5*u)*2
            v=(1-shape)*body+shape*(.55*crack+.65*rumble)+.18*body
        elif kind=="swish":
            phase+=TAU*freq*(1.5-u if shape==0 else .7+2*u)/RATE
            v=(.65*(noise-smooth)+.18*math.sin(phase))*math.sin(math.pi*u)**1.3
        elif kind=="electric":
            phase+=TAU*freq*(1+.28*math.sin(TAU*23*t))/RATE
            v=(.5*math.sin(phase+2*math.sin(phase*2.01))+.25*noise)*(.55+.45*math.sin(TAU*19*t)**2)*math.exp(-2*u)
        elif kind=="laser":
            phase+=TAU*freq*(1.7-1.3*u)/RATE
            v=(math.sin(phase)+.28*math.sin(phase*2))*math.exp(-3*u)
        elif kind=="click":
            v=(.75*math.sin(TAU*freq*t)+.15*noise)*math.exp(-8*u)
        elif kind in ("chime","sparkle"):
            ratios=(1,1.25,1.5,2) if shape else (1.5,1.25,1,.75)
            if slug=="boss-arrival":ratios=(1,1,1.2,.75)
            if kind=="sparkle":ratios=(1,1.5,2,3)
            v=0.
            for j,ratio in enumerate(ratios):
                dt=t-j*duration*.17
                if dt>=0:
                    attack=min(1.,dt/.009)
                    env=attack*math.exp(-dt/(duration*.23))
                    angle=TAU*freq*ratio*dt
                    v+=env*(math.sin(angle)+.20*math.sin(angle*2)+(.09*math.sin(angle*3.01) if kind=="sparkle" else 0))
        else:raise ValueError(kind)
        # Short edge fades avoid clicks; no clipping or silence padding.
        edge=min(1.,i/max(1,RATE*.005),(count-1-i)/max(1,RATE*.025))
        data.append(v*edge)
    peak=max(abs(x) for x in data)
    assert peak>0
    samples=[round(x/peak*18000) for x in data]
    rms=math.sqrt(sum(x*x for x in samples)/count)
    assert 300<rms<15000 and abs(sum(samples)/count)<1000
    assert samples[0]==samples[-1]==0 and max(map(abs,samples))<=18000
    buf=io.BytesIO()
    with wave.open(buf,"wb") as w:
        w.setnchannels(1);w.setsampwidth(2);w.setframerate(RATE)
        w.writeframes(struct.pack("<"+"h"*count,*samples))
    raw=buf.getvalue()
    with wave.open(io.BytesIO(raw),"rb") as w:
        assert (w.getnchannels(),w.getsampwidth(),w.getframerate(),w.getnframes())==(1,2,RATE,count)
        assert len(w.readframes(count))==count*2
    return raw,count
def main():
    p=argparse.ArgumentParser();p.add_argument("--root",type=Path,required=True);p.add_argument("--godot",required=True);p.add_argument("--revision",required=True);a=p.parse_args()
    assert re.fullmatch("[0-9a-f]{40}",a.revision)
    assert len(SPECS)==20 and len({s[0] for s in SPECS})==20
    payload={};entries=[]
    for spec in SPECS:
        slug=spec[0];raw,n=synth(spec);name=slug+".wav";payload[name]=raw
        entries.append(dict(id="audio."+slug+".sound",file=name,sha256=sha(raw),sample_rate=RATE,channels=1,frames=n,format="pcm16",loop=False))
    assert len({e["sha256"] for e in entries})==20
    key=sha(json.dumps(entries,sort_keys=True).encode())
    manifest=dict(schema=1,generation=key,sounds=entries)
    a.root.mkdir(parents=True,exist_ok=True);gens=a.root/"generations";gens.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory(dir=a.root,prefix=".stage-") as d:
        work=Path(d);folder=work/"generation";folder.mkdir()
        for name,raw in payload.items():(folder/name).write_bytes(raw)
        (folder/"manifest.json").write_text(json.dumps(manifest,indent=2)+"\n")
        (work/"project.godot").write_text('config_version=5\n[application]\nconfig/name="Tower audio validation"\n')
        (work/"probe.gd").write_bytes(Path(__file__).with_name("probe.gd").read_bytes())
        env=dict(os.environ,TOWER_AUDIO_DIR=str(folder),XDG_DATA_HOME=str(work/"data"),XDG_CONFIG_HOME=str(work/"config"),XDG_CACHE_HOME=str(work/"cache"))
        result=subprocess.run([a.godot,"--headless","--path",str(work),"--script","res://probe.gd"],env=env,check=False,timeout=100,capture_output=True,text=True)
        print(result.stdout);print(result.stderr)
        assert result.returncode==0 and "P5_AUDIO_IMPORT_OK count=20" in result.stdout and "SCRIPT ERROR" not in result.stderr
        target=gens/key
        if target.exists():
            assert (target/"manifest.json").read_bytes()==(folder/"manifest.json").read_bytes()
            for name,raw in payload.items():assert (target/name).read_bytes()==raw
        else:os.rename(folder,target)
        tmp=work/"current.json";tmp.write_text(json.dumps(dict(manifest,verified_revision=a.revision),indent=2)+"\n");os.replace(tmp,a.root/"current.json")
    print("P5_AUDIO_CATALOG_READY count=20",key)
if __name__=="__main__":main()
