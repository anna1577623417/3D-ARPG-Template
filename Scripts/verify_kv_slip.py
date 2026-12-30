from pathlib import Path
import sys
from kv_slip import analyze, patch_step, measure
import numpy as np

# A stationary world patch, forward drift and no shared vertices.
patch=np.zeros((6,3))
shift=patch.copy()
shift[:,2]=-.17
assert np.allclose(patch_step(patch,shift,.17),0)
assert np.allclose(patch_step(patch,shift,.2),[0,.03])
patch[:3,1]=1
shift[3:,1]=1
assert patch_step(patch,shift,.17) is None
groups,_=analyze(Path(sys.argv[1]))
assert len(groups)==3
for j,(rows,mesh,trace,events) in enumerate(groups):
    ratio=[1,1.25,.75][j]
    assert rows[0]['ratio']==ratio
    assert len(events)==11
    assert all(abs(s['phaseSpeed']-5.149)<.001 and abs(s['actual']-5.149*ratio)<.001 for s in trace[19:])
    for src,e in zip(groups[0][-1],events):
        assert (src['anchor'],src['tick'],src['foot'])==(e['anchor'],e['tick'],e['foot'])
        diff=e['drift']-src['drift']
        assert abs(diff-(ratio-1)*5.149*(e['tick']-e['anchor'])/30)<.001
        if j:assert e['drift']*(1 if j==1 else -1)>.1
    print('PASS',ratio,len(events),'windows')
    for band in (.01,.015,.02):
        _,ev=measure(rows,mesh,band)
        print('near band cm',band*100, 'median net cm L/R',*[round(np.median([e['net'] for e in ev if e['foot']==s])*100,2) for s in 'lr'])
