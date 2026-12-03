"""Original visual-only collectible and reward animations."""
import math, sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/"combat_effects"))
from generate import main, circle, ring, poly, line, radial, N

SPECS=[
("chest-opening","chest",("#ffe6a0","#bd8345"),False),
("rarity-glow","glow",("#f8f5e8","#c2ccd9"),True),
("commander-reveal","commander",("#d9f2ff","#729cbd"),False),
("mod-reveal","mod",("#e5dcff","#9a82c9"),False),
("coin-reward","coin",("#fff0a0","#c9923b"),False),
("gem-reward","gem",("#e1c9ff","#a77ed8"),False),
("key-reward","key",("#f8e6a7","#b89a60"),False),
("resource-reward","resource",("#e2eec5","#8ca879"),False),
("xp-reward","xp",("#c9f7ee","#54aaab"),False),
("level-up","level",("#fff0ab","#cbb05c"),False),
("tier-unlock","tier",("#e3f0ff","#81a3c9"),False),
]

def frame(spec,i):
    slug,kind,(a,b),loop=spec
    t=i/N if loop else i/(N-1)
    q=t*math.tau
    p=.5+.5*math.sin(q)
    lift=math.sin(math.pi*t)
    fade=.36+.64*lift if not loop else .72+.28*p
    y=66-13*lift
    s=ring(64,64,22+29*t if not loop else 36+7*p,b,3,.35+.3*fade)
    for j in range(6):
        angle=j*math.tau/6+(q if loop else t*.5)
        radius=26+22*t if not loop else 42
        s+=poly(radial(64+radius*math.cos(angle),64+radius*math.sin(angle),4+3*lift,4),a,fade)
    if kind=="chest":
        top=57-22*t
        s+=poly([(34,63),(94,63),(89,91),(39,91)],b,.95)
        s+=line([(34,63),(94,63),(89,91),(39,91),(34,63)],a,4,.95)
        s+=poly([(34,63),(40,top),(88,top),(94,63)],a,.92)
        s+=line([(40,top),(88,top)],b,5,.95)
        s+=poly([(58,63),(70,63),(70,77),(58,77)],a,1)
        if i>0:s+=poly(radial(64,top-6,7+13*t,5),a,fade)
    elif kind=="glow":
        s+=ring(64,64,27+5*p,a,5,.8)+poly(radial(64,64,18+6*p,8,q*.2),a,.65)
    elif kind=="commander":
        s+=circle(64,y-12,13,a,fade)+poly([(48,y+4),(80,y+4),(91,y+30),(37,y+30)],b,fade)
        s+=line([(44,y+18),(64,y+28),(84,y+18)],a,3,fade)
    elif kind=="mod":
        s+=poly([(45,y-19),(83,y-19),(92,y),(83,y+19),(45,y+19),(36,y)],b,fade)
        s+=poly([(53,y-11),(75,y-11),(75,y+11),(53,y+11)],a,fade)
        for dx in (-1,1):
            for dy in (-1,1):s+=line([(64+dx*20,y+dy*8),(64+dx*27,y+dy*8)],a,3,fade)
    elif kind=="coin":
        s+=circle(64,y,23,b,fade)+ring(64,y,17,a,4,fade)+line([(64,y-10),(64,y+10)],a,4,fade)
    elif kind=="gem":
        s+=poly([(64,y-26),(88,y-6),(64,y+26),(40,y-6)],b,fade)
        s+=poly([(64,y-26),(75,y-6),(64,y+26),(53,y-6)],a,fade)
        s+=line([(40,y-6),(88,y-6)],a,3,fade)
    elif kind=="key":
        s+=ring(52,y-8,12,a,7,fade)+line([(60,y),(83,y+23),(91,y+15)],b,8,fade)
        s+=line([(76,y+16),(83,y+9)],a,5,fade)
    elif kind=="resource":
        for dx,dy in ((-16,8),(16,8),(0,-15)):
            x=64+dx; z=y+dy
            s+=poly([(x-15,z-7),(x,z-15),(x+15,z-7),(x+15,z+9),(x,z+17),(x-15,z+9)],b,fade)
            s+=poly([(x-15,z-7),(x,z-15),(x+15,z-7),(x,z+1)],a,fade)
    elif kind=="xp":
        s+=poly(radial(64,y,27,5,-math.pi/2),b,fade)+poly(radial(64,y,17,5,-math.pi/2),a,fade)
    elif kind=="level":
        for j in range(2):
            z=y+8-j*18
            s+=line([(42,z+12),(64,z-8),(86,z+12)],a,7,fade)
    elif kind=="tier":
        s+=poly(radial(64,y-11,15,5,-math.pi/2),a,fade)
        s+=line([(43,y+7),(64,y+19),(85,y+7)],b,7,fade)+line([(43,y+19),(64,y+31),(85,y+19)],a,5,fade)
    else:raise ValueError(kind)
    return ('<svg xmlns="http://www.w3.org/2000/svg" width="128" height="128" viewBox="0 0 128 128">'+s+'</svg>\n').encode()

if __name__=="__main__":
    assert len(SPECS)==11
    main(SPECS,frame)
