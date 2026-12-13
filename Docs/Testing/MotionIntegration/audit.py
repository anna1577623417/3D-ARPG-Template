"""Run beside the Unity CSV exports. The older Reverse.csv is optional."""
from pathlib import Path
import csv, math, statistics
root=Path(__file__).resolve().parent
def read(name):
    with (root/(name+'.csv')).open(encoding='utf-8-sig') as f:
        return [{k:(v if k in ('stage','action','foot') or not v else float(v)) for k,v in row.items()} for row in csv.DictReader(f)]
def dist(a,b,foot):
    return math.dist([a[foot+c] for c in 'XYZ'],[b[foot+c] for c in 'XYZ'])
def gap(a,b):return max(dist(a,b,k) for k in ['left','right'])
def check(r,n,hits):
    assert len(r)==n and max(x['legError'] for x in r)<.1
    assert r[-1]['markers']==hits and r[-1]['weight']==0
    assert all(int(x['frame'])==i for i,x in enumerate(r))
    assert all(abs(gap(a,b)-b['stepM'])<.00001 for a,b in zip(r,r[1:]))
for path in ('Brake','Taps','Orbit'):
    for mode in ([0,1,2] if path=='Orbit' else [0,80,120]):
        anchor=read(f'{path}-{mode}-30')
        for hz in ([30] if path=='Orbit' else [30,60,120]):
            s=hz//30
            r=read(f'{path}-{mode}-{hz}')
            check(r,96*s,4 if path=='Taps' else 2)
            assert all((x['action']=='K103')==(x['id']==4) for x in r)
            phase=max(abs(math.remainder(a['phase']-b['phase'],1)) for a,b in zip(anchor,r[::s]))
            ankle=max(gap(a,b) for a,b in zip(anchor,r[::s]))
            print(path,mode,hz,'peak cm / degrees, clock and ankle drift (m)',round(100*max(x['stepM'] for x in r),2),round(max(x['stepDegrees'] for x in r),2),phase,ankle)
            assert phase<1e-4 and ankle<.001
            if path=='Brake':
                for frame,value in [(4,1),(16,0),(28,.5),(45,1),(54,.5),(76,0),(95,1)]:
                    assert abs(r[frame*s]['idle']-value)<1e-5
            if path=='Taps':
                for lo,hi in [(2,3),(11,13),(21,24),(34,50),(66,83)]:
                    window=r[lo*s:hi*s+1]
                    peak=max(x['backWeight'] for x in window)
                    t=next((round(i*1000/hz,1) for i,x in enumerate(window) if x['backWeight']>=.9),None)
                    print('   frame',lo,'peak back',round(peak,3),'T90 ms',t)
                    if hi-lo>4:assert t is not None and t<=160
octants=read('Octants')
assert len(octants)==384
for angle in range(0,360,45):
    for foot in ['LeftFoot','RightFoot']:
        rows=[x for x in octants if x['degrees']==angle and x['foot']==foot]
        assert [x['frame'] for x in rows]==list(range(24))
        def support(k):
            low=min(x[k] for x in rows)
            return {i for i,x in enumerate(rows) if x[k]<=low+.02}
        ref=support('referenceHeight')
        assert ref==support('eightHeight') and max(x['eightErrorM'] for x in rows)<.001
        print(angle,foot,'mean four cm',round(100*statistics.mean(x['fourErrorM'] for x in rows),2),'support mismatch frames',len(ref^support('fourHeight')))
# Matched-clock sweep versus the nearest authored full-cycle sample.
# This describes timing agreement, not ground truth or foot sliding.
for mode in range(3):
    r=read(f'Orbit-{mode}-30')
    for side in ['left','right']:
        # Compare pelvis-relative heights to the nearest sample (same coordinate system).
        ref=read('Orbit-1-30')
        def low(data):
            result=set()
            for start in range(0,96,24):
                values=[x[side+'Y'] for x in data[start:start+24]]
                result.update(start+i for i,h in enumerate(values) if h<=min(values)+.02)
            return result
        print('orbit',mode,side,'low frames',sorted(low(r)),'mismatch vs nearest',len(low(r)^low(ref)))
for path in ('Brake','Taps'):
    for mode in (0,80,120):
        r=read(f'{path}-{mode}-30')
        x=max(r,key=lambda row:row['stepDegrees'])
        print(path,mode,'peak rotation frame',int(x['frame']),'phase',round(x['phase'],3))
