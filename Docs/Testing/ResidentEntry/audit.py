"""Run alongside the Jitter and Resident CSVs without Python -O."""
import csv
from pathlib import Path
from statistics import median
from math import hypot,isfinite

def read(key):
    with open(key+'.csv',encoding='utf-8-sig') as f:
        return list(csv.DictReader(f))

for count in (1,10,20):
    data=read(f'Resident{count}')
    assert len(data)==9
    for stage in ('entry','finish','dispose'):
        us=[float(r[stage+'Us']) for r in data]
        print(count,stage,'us median/range',median(us),min(us),max(us),'bytes median',median(int(r[stage+'Bytes']) for r in data),'calibration',data[0]['calibration'])
for gap in (2,6,10):
    for hz in (30,60,120):
        scale=hz//30
        for fixed in (0,1):
            for mode in range(3):
                rows=read(f'Jitter{gap}-{mode}-{hz}-{fixed}')
                assert len(rows)==96*scale
                if mode==0: ref=rows
                floor=min(float(r['refToeY']) for r in rows)
                near=[]
                for i,r in enumerate(rows):
                    cycle=i//(32*scale)
                    end=(14,52,91)[cycle]*scale
                    begin=end-gap*scale
                    now=float(r['gameTime'])
                    elapsed=now-cycle*32/30
                    assert abs(float(r['progress'])-elapsed/1.3)<1e-6
                    assert int(r['id'])==cycle+1
                    assert int(r['visible'])==int(not begin<=i<end)
                    assert all(isfinite(float(v)) for k,v in r.items() if k not in ('action','status','bone'))
                    sample=not begin<=i<end or (now-begin/hz<1/30-1e-9 if fixed else i==begin)
                    assert int(r['sampled'])==sample
                    assert all(r[k]==ref[i][k] for k in ('gameTime','progress','events'))
                    if sample and mode!=1: assert float(r['handM'])<.001
                    if not sample: assert float(r['stepM'])<1e-5
                    if i==end:assert abs(now-end/hz)<1e-7
                    if not i or r['visible']=='0' or rows[i-1]['visible']=='0':continue
                    prev=rows[i-1]
                    if max(float(r['refToeY']),float(prev['refToeY']))>floor+.03:continue
                    def shift(k):return float(r[k])-float(prev[k])
                    near.append(hypot(shift('toeX')-shift('refX'),shift('toeZ')-shift('refZ')))
                assert int(rows[-1]['events'])==8
                entries=[rows[j*scale] for j in (14,52,91)]
                print(gap,hz,fixed,mode,'hand/ankle cm',[(round(float(r['handM'])*100,2),round(float(r['ankleM'])*100,2)) for r in entries],'near n/max cm',len(near),round(max(near)*100,2) if near else 'unknown')
# Count adjacent near-floor pairs actually overlapping a fade.
pairs=0
for path in Path('.').glob('Jitter*.csv'):
    rows=read(path.stem)
    threshold=min(float(r['refToeY']) for r in rows)+.03
    for a,b in zip(rows,rows[1:]):
        if a['visible']==b['visible']=='1' and max(float(a['refToeY']),float(b['refToeY']))<=threshold:
            pairs+=int(min(float(a['blend']),float(b['blend']))<1)
print('near-floor pairs overlapping fade',pairs)
