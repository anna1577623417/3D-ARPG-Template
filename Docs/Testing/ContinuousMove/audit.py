import csv,math,statistics as stat
from pathlib import Path
def rows(name):
    with open(Path(__file__).parent / (name+'.csv'),encoding='utf-8-sig') as f:
        return list(csv.DictReader(f))
contacts=rows('Contacts')
catalog=Path(__file__).resolve().parent.parent/'HumanoidMasks/MotionIndex.csv'
if not catalog.exists():catalog=Path('Docs/Testing/HumanoidMasks/MotionIndex.csv')
with catalog.open(encoding='utf-8-sig') as f:
    guids={r[0]:r[4] for r in csv.reader(f)}
for row,k in zip(contacts,[6,21,18,22,23,20,17,16,19]):
    assert row['guid']==guids[f'K{k:03}']
assert len(contacts)==9
print('9/9 GUIDs match')
s=rows('Sweep')
print('samples',len(s))
for hz in (30,60,120):
    a=[r for r in s if int(r['hz'])==hz]
    assert len(a)==192*hz//30+1
    if hz==30:base=a
    def peak(col):
        return max(abs(math.remainder(float(x[col])-float(y[col]),1)) for x,y in zip(base,a[::hz//30]))
    print(hz,'max phase error',peak('phase'),'max graph R phase error',peak('rightClipPhase'))
print('peak weight sum error',max(abs(1-sum(float(r[k]) for k in ['idle',*'FBLR'])) for r in s))
half=[1-float(r['idle']) for r in s if r['speed']=='0.5']
print('half speed gait share',min(half),max(half))
for key in ('Circle','Reverse','Restart'):
    a=rows(key)
    assert len(a)==96
    def point(r,foot):return [float(r[foot+c]) for c in 'XYZ']
    def gap(i):return max(math.dist(point(a[i],foot),point(a[i-1],foot)) for foot in ('left','right'))
    print(key,'leg error',max(float(r['legError']) for r in a),'max ankle step (m,frame)',max((gap(i),i) for i in range(1,96)))
    if key=='Reverse':print('reversals',gap(26),gap(62))
    print('marker count changes',[(i,r['markers']) for i,r in enumerate(a) if i and r['markers']!=a[i-1]['markers']])
d=rows('Diagonal')
assert len(d)==96
for j,key in enumerate(('FR','BR','BL','FL')):
    samples=[float(r[foot+'DeltaM']) for r in d[24*j:24*j+24] for foot in ['left','right']]
    print(key,'ankle delta mean/max (m)',stat.mean(samples),max(samples))
for k,id in [('F',1),('B',2)]:
    contact=contacts[id]
    traj=rows('Reverse')
    # Logical half-cycle lengths depend on strike separation. Include only unmixed frames.
    for foot,start,stop,other in [('left','leftIn','leftOut','rightIn'),('right','rightIn','rightOut','leftIn')]:
        span=(int(contact[stop])-int(contact[start]))%24
        length=(int(contact[other])-int(contact[start]))%24
        values=[]
        for row in traj:
            f=(int(row['frame'])-(0 if foot=='left' else 12))%24
            if float(row[k])>.999 and f*length < 12*span:
                values.append((int(row['frame']),round(float(row[foot+'Z']),4)))
        print(k,foot,'support (frame,Z metres)',values)
