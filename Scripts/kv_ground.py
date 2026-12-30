"""Flat-ground world-space measurements for Starter route and height controls."""
import csv
import math
import struct
import sys
from pathlib import Path
import numpy as np


def read(folder, name, count):
    with (folder / (name+'.csv')).open() as f:
        rows = list(csv.DictReader(f))
    file = folder / ('Height.bin' if name=='Height' else 'Mesh.bin')
    with file.open('rb') as f:
        n, m = struct.unpack('<ii', f.read(8))
        tri = np.fromfile(f, '<i4', m).reshape(-1,3)
    assert len(rows)==count and file.stat().st_size==8+4*m+12*n*count
    mesh = np.memmap(file,'<f4',mode='r',offset=8+4*m,shape=(count,n,3))
    assert np.isfinite(mesh).all()
    return rows, mesh, tri


def height(folder):
    rows, mesh, _ = read(folder,'Height',171)
    for i in range(3):
        group = rows[i*57+19:(i+1)*57]
        v = mesh[i*57+19:(i+1)*57]
        lo = v[:,:,1].min(axis=1)
        root = np.array([float(r['rootY']) for r in group])
        print('skin/root min-max/sole min/relative min cm',*[round(x*100,3) for x in
              (float(group[0]['ratio']),root.min(),root.max(),lo.min(),(lo-root).min())])
        if not i:
            reference = lo-root
            floor = float(lo.min())
        assert np.max(abs(reference-(lo-root))) < .001
    return floor


def measure(rows, mesh, floor, band=.015):
    # Mesh axes are world aligned with XZ translation removed by capture.
    trace = []
    events = []
    prev = {}
    for i,(r,v) in enumerate(zip(rows,mesh,strict=True)):
        assert int(r['tick'])==i
        pos = np.array([float(r['x']),0,float(r['z'])])
        yaw = math.radians(float(r['heading']))
        forward = np.array([-math.sin(yaw),math.cos(yaw)])
        ankle = np.array([[float(r[foot+k]) for k in 'XYZ'] for foot in ('left','right')])-pos
        base = floor if np.isscalar(floor) else floor[i]
        ids = np.flatnonzero(v[:,1] <= base+band+.015)
        dist = np.linalg.norm(v[ids,None,:]-ankle,axis=2)
        now = {}
        for j,side in enumerate('LR'):
            idx = ids[(dist[:,j]<.32)&(dist[:,j]<dist[:,1-j])]
            if len(idx)<3:continue
            low = v[idx,1].min()
            if low>base+band:continue
            patch = idx[v[idx,1]<=low+.015]
            old = prev.get(side)
            common = np.intersect1d(old['patch'],patch) if old else []
            if len(common)>=3:
                step = np.median(v[common]-mesh[i-1,common],axis=0)+pos-last
                total = old['total']+step[[0,2]]
                start,axis = old['start'],old['axis']
            else:
                start,axis,total = i,forward,np.zeros(2)
            net = np.linalg.norm(total)
            now[side]=dict(start=start,axis=axis,total=total,patch=patch,net=net,
                           front=total@axis,lateral=total@np.array([axis[1],-axis[0]]),
                           point=v[idx[v[idx,1].argmin()]])
            if i-start>=2:
                events.append((side,start,i))
        trace.append(now)
        prev,last=now,pos
    result=[]
    for side,a,b in events:
        if not a or b+1==len(rows) or trace[b+1].get(side,{}).get('start')==a:continue
        stages=list(dict.fromkeys(r['stage'] for r in rows[a:b+1]))
        q=trace[b][side]
        result.append(dict(foot=side,start=a,end=b,stage='/'.join(stages),
                           **{k:round(q[k]*100,3) for k in ['front','lateral','net']}))
    return trace,result


if __name__=='__main__':
    folder=Path(sys.argv[1])
    floor=height(folder)
    rows,v,_=read(folder,'Trace',510)
    print('route min cm',100*v[:,:,1].min(),'frames below run floor',sum(v[:,:,1].min(axis=1)<floor-.001))
    trace,result=measure(rows,v,floor)
    with open('Steps.csv','w') as out:
        writer=csv.DictWriter(out,fieldnames=result[0],lineterminator='\n')
        writer.writeheader()
        writer.writerows(result)
    for k in sorted({e['stage'] for e in result}):
        group=[e for e in result if e['stage']==k]
        print(k,len(group),max(group,key=lambda e:e["net"]))
    # Independent exploratory pass relative to the low point of each section.
    # Only a search for possible stance, not a physical floor.
    heights=v[:,:,1].min(axis=1)
    gens=np.array([r['generation'] for r in rows])
    relative=np.array([min(heights[gens==g]) for g in gens])
    _,extra=measure(rows,v,relative,.025)
    with open('Candidates.csv','w') as out:
        writer=csv.DictWriter(out,fieldnames=extra[0],lineterminator='\n')
        writer.writeheader()
        writer.writerows(extra)
    print('candidate-only pass',len(extra),'windows')
    for stage in ('TurnStart','Start','Travel','Stop','Corner','Reverse'):
        group=[e for e in extra if stage in e['stage'].split('/')]
        print(stage,len(group),'windows including boundaries')
