"""Offline ADS KB01 index. python index_ads.py ADS.zip [main-ref] from a Git checkout. No archive code executed."""
from pathlib import Path, PurePosixPath
from collections import Counter, defaultdict
from hashlib import sha256
import csv,io,json,re,sys,zipfile,subprocess,stat,graphlib
out=Path(__file__).parent
def save(file,rows):
    with (out/file).open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.DictWriter(f,fieldnames=list(rows[0]),lineterminator='\n');w.writeheader();w.writerows(rows)
def js(name,obj):
    (out/name).write_text(json.dumps(obj,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
def digest(data):return sha256(data).hexdigest()
files=[];archives=[];md={};budget=256*1024**2
def scan(data,root='',depth=0):
    global budget
    assert depth<8
    with zipfile.ZipFile(io.BytesIO(data)) as z:
        total=sum(i.file_size for i in z.infolist());budget-=total
        assert budget>=0
        names=set();start=len(files)
        for i in z.infolist():
            name=i.filename.replace('\\','/')
            assert name not in names and not re.match(r'^(/|[a-zA-Z]:)',name) and '..' not in PurePosixPath(name).parts
            assert not stat.S_ISLNK(i.external_attr>>16) and not i.flag_bits&1
            names.add(name)
            if i.is_dir():continue
            path=root+name;b=z.read(i);h=digest(b);uid='S'+digest(path.encode())[:12]
            ext=Path(name).suffix.lower()
            if ext=='.md':md[path]=b.decode('utf-8-sig')
            files.append(dict(uid=uid,depth=depth,path=path,bytes=len(b),sha256=h,kind=ext,chars=len(md[path]) if path in md else '',firstCopy=''))
            if ext=='.zip' or b.startswith(b'PK\x03\x04') and zipfile.is_zipfile(io.BytesIO(b)):scan(b,path+'!/',depth+1)
        archives.append(dict(path=root or 'ADS.zip',depth=depth,sha256=digest(data),files=sum(not x.is_dir() for x in z.infolist()),recursive=len(files)-start,uncompressed=total,crc='PASS'))
scan(Path(sys.argv[1]).read_bytes())
files.sort(key=lambda x:(x['depth'],x['path']))
first={};by={}
for x in files:
    x['firstCopy']=first.setdefault(x['sha256'],x['uid']);by[x['path']]=x['uid']
assert len(set(by.values()))==len(files)
save('Sources.csv',files);save('Archives.csv',archives)
history=[];ledger=[];ac=[];topic={};qs=[]
for x in files:
    n=x['path']
    if x['depth'] or n not in md:continue
    part=int(n[8]);a=md[n].splitlines();base=n.split('/')[-1]
    code=re.match(r'(\d{3})-',base) if part==6 and '历史问答' in n else None
    key='Q'+code[1] if code else x['uid']
    q=[j for j,s in enumerate(a,1) if s.startswith('## 问题原文')]
    for line in q:
        stamp=re.search(r'\d{4}-\d\d-\d\dT[\d:.]+Z',' '.join(a[line:line+3]))
        qs.append(dict(source=key,line=line,utc=stamp[0] if stamp else ''))
    date=qs[-len(q)]['utc'] if q else ''
    history.append(dict(part=part,source=key,uid=x['uid'],firstUTC=date,questionHeaders=len(q),title=base,ordering='timestamp' if date else 'part only',review='empty file' if not md[n].strip() else 'check empty answer' if '可见回答为空' in n else 'indexed'))
    if not code:continue
    topic[key]=a
    for j,s in enumerate(a,1):
        m=re.match(r'^\|\s*((?:R(?:3[5-9]|4[01])|ACI04-S01)-[PFX]\d+|AC41-\d+)\s*\|(.+)',s)
        if not m:continue
        id=m[1];kind=id.split('-')[-1][0]
        (ac if id.startswith('AC41') else ledger).append(dict(id=id,source=key,line=j,text=m[2].strip(' |'),status={'P':'Proposed','X':'Dependency','F':'Open','0':'NOT RUN'}.get(kind,'NOT RUN')))
save('History.csv',sorted(history,key=lambda x:(x['part'],x['firstUTC'],x['title'])))
save('Questions.csv',sorted(qs,key=lambda x:x['utc']))
save('Ledger.csv',ledger);save('Acceptance.csv',ac)
tasks=[]
for n in sorted(md):
    if '!/' not in n and '/ADS-R41-Handoff/Tasks/' in n:
        a=md[n].splitlines();tasks.append(dict(task=Path(n).stem,uid=by[n],title=a[0],depends=a[2],scope=a[3],accept=a[4],status='Proposed'))
save('Tasks.csv',tasks)
dag=next(md[n] for n in md if '!/' not in n and n.endswith('ADS-R41-Handoff/TaskDAG.md'))
edges=re.findall(r'(T\d\d) --> (T\d\d)',dag)
g=graphlib.TopologicalSorter()
for x,y in edges:g.add(y,x)
assert len(tasks)==23 and set(g.static_order())=={r['task'] for r in tasks}
save('Edges.csv',[dict(before=x,after=y) for x,y in edges])
def git(*args):return subprocess.check_output(['git',*args]).decode()
ref=git('rev-parse',sys.argv[2]).strip()
tree=git('ls-tree','-r','--name-only',ref,'Assets').splitlines()
def show(n):return git('show',ref+':'+n)
defs={};ids={}
for n in tree:
    if n.endswith('.asmdef'):
        v=json.loads(show(n));defs[v['name']]=(n,v)
        ids['GUID:'+re.search('guid: (.*)',show(n+'.meta'))[1]]=v['name']
asm=[];g=graphlib.TopologicalSorter()
for name,(n,v) in defs.items():
    refs=[ids.get(k,k) for k in v.get('references',[])]
    local=[k for k in refs if k in defs];g.add(name,*local)
    asm.append(dict(name=name,path=n,local=' '.join(local),externalOrUnknown=' '.join(set(refs)-set(local)),platforms=' '.join(v.get('includePlatforms',[]))))
save('Assemblies.csv',asm)
outer=[x for x in files if x['depth']==0]
info=dict(main=ref,zip=digest(Path(sys.argv[1]).read_bytes()),filesByDepth=Counter(x['depth'] for x in files),zipByDepth=Counter(x['depth'] for x in archives),totalFiles=len(files),uniqueBytesByHash=len(first),outerMD=len(history),outerChars=sum(x['chars'] or 0 for x in outer),mdAll=len(md),questionHeaders=len(qs),dated=sum(bool(q['utc']) for q in qs),parts=Counter(x['part'] for x in history),ledger=Counter(x['status'] for x in ledger),accept=len(ac),dagEdges=len(edges),assemblies=list(g.static_order()),asmref=[n for n in tree if n.endswith('.asmref')])
js('Inventory.json',info);print(info)
with zipfile.ZipFile(sys.argv[1]) as z:
    sets=[json.loads(z.read(n)) for n in z.namelist() if n.endswith('/R41/tasks.json') or n.endswith('/ADS-R41-Handoff/tasks.json')]
assert len(sets)==2 and sets[0]==sets[1] and len(sets[0])==23
for t,r in zip(sets[0],tasks):
    assert t['id']==r['task'] and t['title'] in r['title'] and t['status']==r['status']
    assert r['accept']=='验收：'+t['acceptance'] and r['scope']=='范围：'+t['scope']
    assert sorted(t['deps'])==sorted(re.findall('T[0-9]{2}',r['depends']))==sorted(x for x,y in edges if y==t['id'])
    r['phase']=t['phase']
save('Tasks.csv',tasks)
jl=[]
for j,s in enumerate(topic['Q045'],1):
    if re.match(r'^\| JL-\d+ \|',s):
        k,test,evidence=s.strip(' |').split(' | ')
        jl.append(dict(id=k,source='Q045',line=j,test=test,historical=evidence,current='NOT RUN'))
assert len(jl)==24
save('JointLabs.csv',jl)
print(Counter(r['phase'] for r in tasks),Counter(x['depth'] for x in files if x['uid']==x['firstCopy']))
print('empty',[(x['uid'],x['path']) for x in files if not x['bytes']])
print([s for s in topic['Q047'] if 'R41-X' in s][-3:])
def check():
    req=list(csv.DictReader((out/'Requirements.tsv').open(encoding='utf8'),delimiter='\t'))
    assert len({x['id'] for x in req})==len(req)==32
    assert len(set(x['source'] for x in history))==len(history)
    assert len({x['id'] for x in ledger})==len(ledger)==463
    for r in req:
        a=topic[r['source']];lo,*hi=map(int,r['lines'].split('-'))
        assert 0<lo<=(hi or [lo])[0]<a.index('## 回答原文')+1
        assert r['ledger'] in {x['id'] for x in ledger}
        assert r['task'] in {x['task'] for x in tasks}
        assert r['acceptance'] in {x['id'] for x in ac}|{'UX-01','UX-02','UX-03','TRACE-01','BASE-01','BASE-02'}
    for k,count in enumerate([12,11,15,16,18,18,7],35):
        assert {r['id'] for r in ledger if r['id'].startswith(f'R{k}-F')}=={f'R{k}-F{i:02}' for i in range(1,count+1)}
    assert len(ac)==22 and len(set(x['id'] for x in ac))==22
    assert len({x['id'] for x in jl})==24
    assert len(archives)==57 and len(files)==881 and not any(a['externalOrUnknown'] for a in asm)
    js('Validation.json',dict(archiveCRC='PASS',nestedNamesAndPaths='PASS',tasksJsonVsMarkdownAndDAG='PASS',staticAssemblyDAG='PASS',requirementsReferences='PASS',requirements=Counter(r['kind'] for r in req),openIdContinuity='PASS',Unity='NOT RUN',historicalLabs='NOT RUN',manualApproval='PENDING'))
check()
