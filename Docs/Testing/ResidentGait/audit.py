"""Run beside the Edge, Rest and Pulse CSV exports."""
from pathlib import Path
import csv, math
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
for path in ('Edge','Rest','Pulse'):
    for mode in range(3):
        anchor=read(f'{path}-{mode}-30')
        for hz in (30,60,120):
            r=read(f'{path}-{mode}-{hz}')
            s=hz//30
            check(r,96*s,4 if path=='Pulse' else 2)
            assert all((x['action']=='K103')==(x['id']==4) for x in r)
            phase=max(abs(math.remainder(a['phase']-b['phase'],1)) for a,b in zip(anchor,r[::s]))
            ankle=max(gap(a,b) for a,b in zip(anchor,r[::s]))
            print(path,mode,hz,'peak cm / degrees, clock and ankle drift (m)',round(100*max(x['stepM'] for x in r),2),round(max(x['stepDegrees'] for x in r),2),phase,ankle)
            assert phase<1e-4 and ankle<.001
            if path=='Edge':
                assert all(abs(x['idle']-.5)<1e-5 for x in r)
            if path=='Rest':
                assert all(x['idle']==1 and abs(x['phase']-10/24)<1e-5 for x in r[12*s:76*s])
                print('restart cm, degrees',round(max(x['stepM'] for x in r[76*s:86*s])*100,2),round(max(x['stepDegrees'] for x in r[76*s:86*s]),2))
            if path=='Pulse':
                for lo,hi in [(2,3),(11,13),(21,24),(34,50),(66,83)]:
                    window=r[lo*s:hi*s+1]
                    peak=max(x['backWeight'] for x in window)
                    t=next((round(i*1000/hz,1) for i,x in enumerate(window) if x['backWeight']>=.9),None)
                    release=next(i for i,x in enumerate(r[hi*s:]) if x['backWeight']<=.1)*1000/hz
                    print('  at',lo,'peak',round(peak,3),'T90',t,'release',round(release,1))
                    if hi-lo>4:assert t is not None and t<=160 and release<=160
