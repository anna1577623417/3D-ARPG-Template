import csv,math
from pathlib import Path

def read(stem):
    with Path(stem+'.csv').open(encoding='utf-8-sig') as f:
        return list(csv.DictReader(f))

lease=read('Lease')
assert len(lease)==64
for i,x in enumerate(lease):
    assert int(x['iteration'])==i and int(x['nodes'])==10 and int(x['outputs'])==1
print('calibration',lease[0],lease[-1])
for key in ('Breathe','Stride','Rebind'):
    for hz in (30,60,120):
        s=hz//30
        reference=read(f'{key}-0-{hz}')
        for mode in range(3):
            rows=read(f'{key}-{mode}-{hz}')
            assert len(rows)==96*s
            for i,x in enumerate(rows):
                assert int(x['frame'])==i and x['action']=='K125'
                assert all(math.isfinite(float(v)) for k,v in x.items() if k!='action')
                skip=mode!=0 and 15*s<=i<34*s
                tick=15*s-1 if skip else i-19*s if mode==1 and i>=34*s else i
                assert int(x['sampled'])==int(not skip) and int(x['tick'])==tick
                for field in ('phase','angle','weight'):
                    assert abs(float(x[field])-float(reference[tick][field]))<1e-5
                if tick==i:assert float(x['error'])<.1
            peak=max(float(x['error']) for x in rows[34*s:])
            if mode==1:assert peak>1
            print(key,hz,mode,'evaluations',sum(int(x['sampled']) for x in rows),'resume cm',round(float(rows[34*s]['stepM'])*100,2),'peak deg',round(peak,3))
