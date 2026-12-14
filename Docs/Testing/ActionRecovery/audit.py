"""Run next to the private ActionRecovery CSV exports."""
import csv,math
from pathlib import Path

def read(key,mode,hz):
    with Path(f'{key}-{mode}-{hz}.csv').open(encoding='utf-8-sig') as f:
        return list(csv.DictReader(f))

for key in ('Multi','LateCancel','Prewarm'):
    for hz in (30,60,120):
        s=hz//30
        ref=read(key,0,hz)
        for mode in range(3):
            rows=read(key,mode,hz)
            assert len(rows)==len(ref)==96*s
            game=0
            for i,r in enumerate(rows):
                pause=key=='Prewarm' and 32*s<=i<41*s
                hidden=mode!=0 and 12*s<=i<36*s-(mode==1)
                if i and not pause:game+=1/hz
                assert int(r['frame'])==i and int(r['paused'])==int(pause)
                assert int(r['sampled'])==int(not hidden)
                assert abs(float(r['gameTime'])-game)<1e-6
                for k in ('action','id','status','events','gameTime','phase','weight'):
                    assert r[k]==ref[i][k],(key,hz,mode,i,k)
                # Check marker windows against elapsed logical seconds, independent
                # of both rendering policies. Allow one tick at exact float ties.
                changes=[] if key=='Prewarm' else [j*s for j in (16,22,29) if i>=j*s]
                cancelled=key=='LateCancel' and i>=36*s-1
                assert int(r['id'])==1+len(changes)
                elapsed=game if not changes else (i-changes[-1]+1)/hz
                events=int(r['events'])
                thresholds=[] if cancelled else [.24*1.3,.61*1.3,1.3,1.3]
                offset=(1+len(changes) if changes else 0)+cancelled
                if not hidden and (cancelled or pause):assert float(r['blend'])==1
                if mode==2 and key=='Multi' and i==36*s:assert float(r['blend'])==.25
                assert offset+sum(elapsed>t+1e-8 for t in thresholds)<=events<=offset+sum(elapsed>=t-1e-8 for t in thresholds)
                if pause:assert r['events']==rows[i-1]['events']
                assert all(math.isfinite(float(v)) for k,v in r.items() if k not in ('action','status'))
                if hidden:assert float(r['stepM'])<1e-5
                if float(r['blend'])==1:assert float(r['error'])<.1
            at=36*s
            assert rows[at]['status']==dict(LateCancel='Cancelled',Multi='Running',Prewarm='Paused')[key]
            assert rows[at]['action']==dict(LateCancel='BASE',Multi='K103',Prewarm='K125')[key]
            assert int(rows[-1]['events'])==dict(LateCancel=5,Multi=8,Prewarm=4)[key]
            assert float(rows[-1]['blend'])==1
            stable=next(j for j,x in enumerate(rows[at:]) if float(x['blend'])==1)
            print(key,hz,mode,'events at return',rows[at]['events'],'pre cm',round(float(rows[at-1]['stepM'])*100,2),'first cm/deg',round(float(rows[at]['stepM'])*100,2),round(float(rows[at]['error']),2),'peak cm in 0.4s',round(max(float(x['stepM']) for x in rows[at:at+12*s])*100,2),'eval through sync',stable+1)
