"""Run beside ViewCost.csv and the 15 scenario tables."""
import csv
import statistics
from pathlib import Path

def read(name):
    with Path(name+'.csv').open(encoding='utf-8-sig') as f:
        return list(csv.DictReader(f))

cost=read('ViewCost')
for stage in '012':
    series=[float(r['us']) for r in cost if r['stage']==stage]
    assert len(series)==9 and min(series)>0
    print('cost',stage,statistics.median(series),min(series),max(series))
for case in ('Pan','Yaw','Zoom'):
    for mode,delay in enumerate((96,0,1,2,4)):
        rows=read(f'{case}-{mode}-30')
        assert len(rows)==96
        if not mode:
            ref=rows
        hidden=0
        forecasts=[]
        fades=[]
        for i,r in enumerate(rows):
            outside=i in (12,24,25,72,74) or 34<=i<=37 or 48<=i<=59
            hidden=hidden+1 if outside else 0
            assert int(r['visible'])==int(not outside)
            assert int(r['sampled'])==int(hidden<=delay)
            assert int(r['paused'])==int(24<=i<=26)
            assert int(r['id'])==1+(i>=12)+(i>=36)
            assert r['action']==('K125' if i<12 or i>=36 and i<74 else 'BASE' if i>=35 else 'K103'),(case,i,r)
            assert all(r[k]==ref[i][k] for k in ('gameTime','status','events','action'))
            if int(r['predict']): forecasts.append(i)
            if float(r['blend'])==1: assert float(r['error'])<.1
            if 0<float(r['blend'])<1: fades.append(i)
        assert fades==([] if not mode else [60,61,62]+([73] if delay==0 else [])), fades
        assert int(rows[-1]['events'])==8
        print(case,delay,sum(int(r['sampled']) for r in rows),forecasts,
              [(i,round(float(rows[i]['error']),2),round(float(rows[i]['stepM'])*100,2)) for i in (38,60,73)])
