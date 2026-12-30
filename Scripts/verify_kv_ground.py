"""Compare replay to prior route and independently track fixed low vertices."""
from kv_ground import height, read, measure
import csv
import numpy as np
from pathlib import Path
import sys

folder=Path(sys.argv[1])
with open(sys.argv[2]) as stream:
    old=[r for r in csv.DictReader(stream) if r['variant']=='Fade']
rows,v,_=read(folder,'Trace',510)
assert len(old)==len(rows) and all(all(a[k]==b[k] for k in a) for a,b in zip(old,rows))
print('PASS 510 Fade samples reproduced')
floor=height(folder)
assert .055<floor<.057
assert (v[:,:,1].min(axis=1)<floor-.001).sum()==18
trace,events=measure(rows,v,floor)
for a,b,side in [(59,69,'L'),(201,204,'L'),(211,214,'R'),(286,290,'L'),(347,349,'R'),(422,424,'L')]:
    q=trace[b][side]
    assert q['start']==a
    ids=trace[a][side]['patch']
    def pos(i):
        return v[i,ids][:,[0,2]] + np.array([float(rows[i][k]) for k in 'xz'])
    fixed=np.linalg.norm(np.median(pos(b)-pos(a),axis=0))
    print(a,b,side,'moving patch / initial fixed IDs cm',round(q['net']*100,2),round(fixed*100,2),
          'initial IDs',len(ids),'remain near throughout',len(set.intersection(*(set(trace[t][side]['patch']) for t in range(a,b+1)))))
    if a in (59,347):assert fixed>.25
    assert np.isclose(q['net'],np.hypot(q['front'],q['lateral']))
print('PASS geometry checks, no ground contact assumed')
