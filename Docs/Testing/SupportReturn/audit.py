"""Run beside nine pose tables and the three Resident timings."""
import csv, math, statistics

def read(key):
    with open(key+'.csv',encoding='utf-8-sig') as f:
        return list(csv.DictReader(f))

for n in (1,10,20):
    data=read(f'Resident{n}')
    assert len(data)==9
    peak=max(data,key=lambda r:float(r['finishUs']))
    for k in ('finishUs','advanceUs','returnUs','heapDelta','heapProbe','calibration'):
        values=[float(r[k]) for r in data]
        print(n,k,'median',statistics.median(values),'at peak',peak[k])
for key in ('ForwardLeft','ForwardRight','SideLeft'):
    for mode in range(3):
        rows=read(f'{key}-{mode}')
        if mode==0:ref=rows
        assert len(rows)==96 and int(rows[-1]['events'])==10
        for i,r in enumerate(rows):
            assert int(r['frame'])==i
            assert all(r[k]==ref[i][k] for k in ('visible','sampled','events','id','gameTime','phase'))
            if int(r['sampled']):assert float(r['handM'])<.001
        for start in (16,40,64):
            window=rows[start:start+3]
            assert all(float(r['refHeight'])<=.03 and int(r['visible']) for r in window)
            assert [float(r['blend']) for r in window]==([1]*3 if not mode else [.25,.5,.75])
            def dist(a,b,x='x',z='z'):
                return 100*math.hypot(float(a[x])-float(b[x]),float(a[z])-float(b[z]))
            path=sum(dist(a,b) for a,b in zip(window,window[1:]))
            base=sum(dist(a,b,'refX','refZ') for a,b in zip(window,window[1:]))
            error=max(100*math.hypot(float(r['x'])-float(r['refX']),
                                     float(r['z'])-float(r['refZ'])) for r in window)
            height=max(abs(float(r['height'])-float(r['refHeight'])) for r in window)*100
            if mode!=1:assert error<.1 and height<.1
            print(key,mode,start,'path/base/offset/vertical cm',*[round(x,2) for x in (path,base,error,height)])
