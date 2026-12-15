"""Run beside the nine 30 Hz CSV exports, using Python 3 without -O."""
import csv
import math

for case, final in [('Swap',7), ('Abort',3), ('Freeze',9)]:
    for mode in range(3):
        with open(f'{case}-{mode}-30.csv',encoding='utf-8-sig') as f:
            rows=list(csv.DictReader(f))
        assert len(rows)==96
        if not mode:
            ref=rows
        hidden={i for i in range(96) if 12<=i<36 or 48<=i<56 or i in (72,74)}
        for i,r in enumerate(rows):
            assert int(r['frame'])==i
            assert int(r['visible'])==(i not in hidden)
            assert int(r['predict'])==(i in (35,49,50))
            sampled=not mode or i not in hidden or (mode==1 and i in (35,49,50))
            assert int(r['sampled'])==sampled
            assert all(math.isfinite(float(v)) for k,v in r.items() if k not in ('action','status'))
            assert int(r['paused'])==(case=='Freeze' and 36<=i<42)
            for field in ('action','id','status','events','gameTime'):
                assert r[field]==ref[i][field]
            if not sampled:
                assert float(r['stepM'])<1e-5
            fades={'Swap':{56:.25,57:.5,58:.75,73:.25},
                   'Freeze':{73:.25,75:.25,76:.5,77:.75},'Abort':{}}
            blend=fades[case].get(i,1) if mode==2 and sampled else int(sampled)
            assert float(r['blend'])==blend
            if blend==1:
                assert float(r['error'])<.1
        assert rows[36]['action']==dict(Swap='K103',Abort='BASE',Freeze='K125')[case]
        assert int(rows[56]['id'])==dict(Swap=2,Abort=1,Freeze=3)[case]
        assert int(rows[-1]['events'])==final
        print(case,mode,sum(int(r['sampled']) for r in rows),
              [(i,round(float(rows[i]['stepM'])*100,2),round(float(rows[i]['error']),2)) for i in (35,36,50,56,59)])
