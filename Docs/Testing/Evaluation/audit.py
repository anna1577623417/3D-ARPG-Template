import csv, statistics
def read(name):
    with open(name+'.csv', encoding='utf-8-sig') as f:
        return list(csv.DictReader(f))
for key in ('Run','Strafe','Back'):
    for mode in range(3):
        rows=read(f'{key}-{mode}')
        if not mode: ref=rows
        assert len(rows)==96
        for i,r in enumerate(rows):
            assert int(r['frame'])==i
            assert all(r[k]==ref[i][k] for k in ('angle','id','status','events','gameTime'))
        foot,hand=[max(float(r[k]) for r in rows) for k in ('foot','hand')]
        if mode==1: assert foot>.05
        else: assert max(foot,hand)<.001
        print(key,mode,'peak foot/hand cm',round(foot*100,3),round(hand*100,3),
              'median ticks after 6 frames',statistics.median(int(r['ticks']) for r in rows[6:]))
for key in ('Finish','Cancel','Chain'):
    a,b=read('Counts'+key)
    assert a['terminal']==b['terminal']
    assert all(a[k]==b[k]=='1' for k in ('markers','finished'))
    assert all(int(a[k])-int(b[k])==1 for k in ('restore','repeat','changed'))
    assert a['speedChange']==b['speedChange']=='2'
    print(key, a['terminal'], a['restore'], b['restore'])
