"""Run beside the Unity CSV exports. The older Reverse.csv is optional."""
from pathlib import Path
import csv, math, statistics
root=Path(__file__).resolve().parent
def read(name):
    with (root/(name+'.csv')).open(encoding='utf-8-sig') as f:
        return [{k:(v if k in ('stage','action') or not v else float(v)) for k,v in row.items()} for row in csv.DictReader(f)]
def dist(a,b,foot):
    return math.dist([a[foot+c] for c in 'XYZ'],[b[foot+c] for c in 'XYZ'])
def gap(a,b):return max(dist(a,b,k) for k in ['left','right'])
def check(r,n,hits):
    assert len(r)==n and max(x['legError'] for x in r)<.1
    assert r[-1]['markers']==hits and r[-1]['weight']==0
    assert all(int(x['frame'])==i for i,x in enumerate(r))
    assert all(abs(gap(a,b)-b['stepM'])<.00001 for a,b in zip(r,r[1:]))
prev=root.parent/'ContinuousMove/Reverse.csv'
ref=read('../ContinuousMove/Reverse') if prev.exists() else None
for path in ['Switch','Interrupt']:
    print(path)
    for hz in [30,60,120]:
        scale=hz//30
        series={ms:read(f'{path}-{ms}-{hz}') for ms in (0,80,120,160)}
        for ms,r in series.items():
            check(r,96*scale,2 if path=='Switch' else 4)
            if hz==30 and path=='Switch' and ms==0 and ref:
                assert max(gap(x,y) for x,y in zip(ref,r))<.001
                print('baseline max diff',max(gap(x,y) for x,y in zip(ref,r)))
            assert all(abs(x['weight']-y['weight'])<1e-5 and x['markers']==y['markers'] for x,y in zip(r,series[0]))
            anchor=read(f'{path}-{ms}-30')
            assert max(abs(math.remainder(a['phase']-b['phase'],1)) for a,b in zip(anchor,r[::scale]))<1e-4
            assert max(gap(a,b) for a,b in zip(anchor,r[::scale]))<.001
            if path=='Interrupt':
                print(hz,ms,'peak m %.4f'%max(x['stepM'] for x in r),'max angle %.2f'%max(x['stepDegrees'] for x in r),'hits',[i for i,x in enumerate(r) if i and x['markers']!=r[i-1]['markers']])
                continue
            score=[]
            for at,target in [(26,1),(62,0)]:
                start=at*scale
                stop=start+9*scale
                window=r[start:stop]
                peak=max(x['stepM'] for x in window)
                direct=max(x['stepM'] for x in series[0][start:stop])
                delay=next(i for i,x in enumerate(window) if abs(target-x['backWeight'])<=.100001)*1000/hz
                score.append((peak,100*(1-peak/direct),delay,max(x['stepDegrees'] for x in window)))
            print(hz,ms,'peak m, reduction %, T90 ms, peak degrees:',*[tuple(round(z,4) for z in w) for w in score],'PASS' if all(w[1]>=50 and w[2]<=160 for w in score) else 'MISS')
            assert max(x['idle'] for x in r)<1e-5
half=[read(f'Half-{i}-30') for i in range(3)]
for r in half:check(r,96,2)
for angle in range(0,360,45):
    print('angle',angle,'motion, mean ankle difference vs authored (m)')
    for j,r in enumerate(half):
        pairs=[(x,y) for x,y in zip(r,half[2]) if x['angle']==angle]
        print(j,round(1-pairs[0][0]['idle'],4),round(statistics.mean(dist(x,y,k) for x,y in pairs for k in ('left','right')),4))
for path in ['Switch','Interrupt']:
    for hz in [30,60,120]:
        for mode in [0,80,120,160]:
            r=read(f'{path}-{mode}-{hz}')
            for i,x in enumerate(r):
                assert abs(math.remainder(x['phase']-i/(hz*.8),1))<1e-4
                expected_action = 'K103' if path=='Interrupt' and i>=38*(hz//30) else 'K125'
                assert x['action']==expected_action,(path,hz,mode,i,x['action'],expected_action)
                assert 0<=x['backWeight']<=1 and x['idle']==0
            changes=[i for i,x in enumerate(r) if i and x['markers']!=r[i-1]['markers']]
            expected=[(9,.2,1.4333333),(9,.8,1.4333333)] if path=='Switch' else [
                (12,.2,1.4333333),(24,.2,1.4333333),(38,.2,1.3333333),(38,.8,1.3333333)]
            assert len(changes)==len(expected)
            for i,(start,p,duration) in zip(changes,expected):
                assert -1e-6<=i/hz-start/30-p*duration<=1/hz+1e-6
print('PASS phase, weight bounds, marker sequence and delivery within one simulation tick')
