"""Check the 54 CSV recordings independently and summarize first visible poses."""
import csv, statistics, math
def read(name):
    with open(name+'.csv',encoding='utf-8-sig') as stream:
        return list(csv.DictReader(stream))
for n in (1,5,10,20):
    rows=[r for r in read('ReturnCost') if int(r['count'])==n]
    assert len(rows)==15
    times=[float(r['us']) for r in rows]
    print(n,'actors median,range(us),bytes',statistics.median(times),min(times),max(times),sorted(set(int(r['bytes']) for r in rows)))
for gap in (1,8,12):
    for hz in (30,60,120):
        scale=hz//30
        for fixed in (0,1):
            for mode in (0,1,2):
                rows=read(f'Gap{gap}-{mode}-{hz}-{fixed}')
                assert len(rows)==96*scale
                if not mode: ref=rows
                for i,r in enumerate(rows):
                    cycle=i//(32*scale)
                    end=(14,52,91)[cycle]*scale
                    start=end-gap*scale
                    stop=start+(scale if fixed else 1)
                    assert int(r['id'])==cycle+1
                    assert int(r['visible'])==(not start<=i<end)
                    sample=not stop<=i<end
                    assert int(r['sampled'])==sample
                    assert all(ref[i][k]==r[k] for k in ('gameTime','events','progress','id'))
                    assert abs(float(r['gameTime'])-i/hz)<1e-6
                    blend=float(sample)
                    if mode and stop<end and end<=i<end+3*scale:
                        blend=.25+(i-end)*7.5/hz
                    assert abs(float(r['blend'])-blend)<1e-5
                    if blend==1:assert float(r['error'])<.1
                    if mode==2 and sample:assert float(r['upper'])<.1
                    if not sample:assert float(r['stepM'])<.00001
                assert int(rows[-1]['events'])==8
                print(gap,hz,fixed,mode,[(r['bone'],round(float(r['error']),2),round(float(r['upper']),2),round(float(r['stepM'])*100,2)) for r in (rows[i*scale] for i in (14,52,91))])
