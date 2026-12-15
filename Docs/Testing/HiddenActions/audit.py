"""Run next to the private HiddenActions CSV exports."""
import csv,math
from pathlib import Path

def read(key,mode,hz):
    with Path(f'{key}-{mode}-{hz}.csv').open(encoding='utf-8-sig') as f:
        return list(csv.DictReader(f))

for key in ('Finish','Cancel','SwitchHidden','Pause'):
    for hz in (30,60,120):
        s=hz//30
        ref=read(key,0,hz)
        for mode in range(3):
            rows=read(key,mode,hz)
            assert len(rows)==len(ref)==96*s
            game=0
            for i,r in enumerate(rows):
                pause=key=='Pause' and (16*s<=i<25*s or 32*s<=i<41*s)
                hidden=mode!=0 and 12*s<=i<36*s
                if i and not pause:game+=1/hz
                assert int(r['frame'])==i and int(r['paused'])==int(pause)
                assert int(r['sampled'])==int(not hidden)
                assert abs(float(r['gameTime'])-game)<1e-6
                for k in ('action','id','status','events','gameTime','phase','weight'):
                    assert r[k]==ref[i][k],(key,hz,mode,i,k)
                # Check marker windows against elapsed logical seconds, independent
                # of both rendering policies. Allow one tick at exact float ties.
                replaced=key in ('Cancel','SwitchHidden') and i>=20*s
                assert int(r['id'])==(2 if replaced and key=='SwitchHidden' else 1)
                elapsed=game if not replaced else (i-20*s+1)/hz
                duration=.85 if key=='Finish' else 1.3
                events=int(r['events'])
                thresholds=[] if replaced and key=='Cancel' else [.24*duration,.61*duration,duration,duration]
                offset=2 if replaced else 0
                assert offset+sum(elapsed>t+1e-8 for t in thresholds)<=events<=offset+sum(elapsed>=t-1e-8 for t in thresholds)
                if pause:assert r['events']==rows[i-1]['events']
                assert all(math.isfinite(float(v)) for k,v in r.items() if k not in ('action','status'))
                if hidden:assert float(r['stepM'])<1e-5
                if float(r['blend'])==1:assert float(r['error'])<.1
            at=36*s
            assert rows[at]['status']==dict(Finish='Completed',Cancel='Cancelled',SwitchHidden='Running',Pause='Paused')[key]
            assert rows[at]['action']==dict(Finish='BASE',Cancel='BASE',SwitchHidden='K103',Pause='K125')[key]
            assert int(rows[-1]['events'])==dict(Finish=4,Cancel=2,SwitchHidden=6,Pause=4)[key]
            assert float(rows[-1]['blend'])==1
            stable=next(j for j,x in enumerate(rows[at:]) if float(x['blend'])==1)
            print(key,hz,mode,'events at return',rows[at]['events'],'first cm/deg',round(float(rows[at]['stepM'])*100,2),round(float(rows[at]['error']),2),'peak cm in 0.4s',round(max(float(x['stepM']) for x in rows[at:at+12*s])*100,2),'eval through sync',stable+1)
