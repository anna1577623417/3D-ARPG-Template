import csv, math, statistics
from pathlib import Path

def read(stem):
    with Path(stem+'.csv').open(encoding='utf-8-sig') as f:
        return list(csv.DictReader(f))

# Recover continuous gait time before comparing. Each frame advances at most one 24th of a cycle.
def unwrap(rows):
    value=0.
    last=0.
    for row in rows:
        current=float(row['phase'])
        delta=math.remainder(current-last,1)
        assert -1e-8<=delta<=1/24+1e-8
        value+=delta
        row['phase']=value
        last=current

for path in ('Turns','Flick','Coast'):
    for ms in (0,80,120):
        anchor=read(f'{path}-{ms}-30')
        unwrap(anchor)
        for hz in (30,60,120):
            rows=read(f'{path}-{ms}-{hz}')
            s=hz//30
            assert len(rows)==96*s
            for i,x in enumerate(rows):
                assert int(x['frame'])==i and x['action']=='K125'
                assert all(math.isfinite(float(v)) for k,v in x.items() if k!='action')
                assert 0<=float(x['remaining'])<=1.00001
                if path!='Coast':assert float(x['idle'])==0
            unwrap(rows)
            for a,b in zip(anchor,rows[::s]):
                for field in ('phase','idle','weight','remaining'):
                    assert abs(float(a[field])-float(b[field]))<1e-5,(path,ms,hz,field)
            if path=='Coast':
                assert all(float(rows[i*s]['idle'])==1 for i in (16,42,94))
            changes=[8,9,11,14,35,58] if path=='Flick' else [8,20,34,48,62,78]
            latency=[]
            for start,end in zip(changes,changes[1:]+[96]):
                window=rows[start*s:end*s]
                t=next((i for i,x in enumerate(window) if float(x['remaining'])<=.1),None)
                latency.append(None if t is None else round(t*1000/hz,2))
                if end-start>4:assert t is not None and t*1000/hz<=160
            print(path,ms,hz,'peak cm',round(max(float(x['stepM']) for x in rows)*100,2),'time to absolute gap <=0.1 ms',latency)
m=read('Crowd')
assert len(m)==40
for count in ('1','4'):
    for stage in ('bind','idle','moving','dispose'):
        block=[x for x in m if x['count']==count and x['stage']==stage]
        assert sorted(int(x['round']) for x in block)==list(range(5))
        costs=[float(x['us']) for x in block]
        assert all(0<x<math.inf for x in costs)
        print(count,stage,'median/min/max us',*[round(x,2) for x in (statistics.median(costs),min(costs),max(costs))],'max bytes',max(int(x['bytes']) for x in block))
