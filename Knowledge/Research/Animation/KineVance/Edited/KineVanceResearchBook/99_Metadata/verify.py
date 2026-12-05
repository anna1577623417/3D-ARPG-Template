#!/usr/bin/env python3
"""Validate this KineVance Research Book Vault (stdlib only)."""
from pathlib import Path
import csv,hashlib,re,json,sys,zipfile
root=Path(__file__).resolve().parents[1]
issues=[]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
rows=list(csv.DictReader((root/'99_Metadata/SourceManifest.csv').open(encoding='utf-8-sig',newline='')))
for r in rows:
 p=root/r['vault_path']
 if not p.exists() or sha(p)!=r['sha256'] or p.stat().st_size!=int(r['size_bytes']):issues.append('source integrity: '+r['vault_path'])
mds=list(root.rglob('*.md'));mdnames={str(p.relative_to(root)).removesuffix('.md') for p in mds}
for p in mds:
 if str(p.relative_to(root)).startswith(('90_Sources/','80_Conversation/TurnFiles/')):continue
 for raw in re.findall(r'!?\[\[([^\]]+)\]\]',p.read_text('utf8')):
  path=raw.split('|')[0].split('#')[0].removesuffix('.md')
  if '/' in path and path not in mdnames:issues.append('broken wikilink '+str(p.relative_to(root))+' -> '+path)
chap=list((root/'01_Book').rglob('*.md'))
uids=[];chapnos=[]
for p in chap:
 s=p.read_text('utf8')
 uid=re.search(r'^uid:\s*"?([^"\n]+)',s,re.M);no=re.search(r'^chapter_no:\s*"?([0-9.]+)',s,re.M)
 if not uid or not no:issues.append('missing chapter uid/no '+str(p));continue
 uids.append(uid.group(1));chapnos.append(no.group(1))
 if 'body_mode: "edited"' not in s or 'editorial_status: "needs_review"' not in s:issues.append('bad editing status '+str(p))
 if '## 问题、结论与技术逻辑' not in s:issues.append('empty book chapter '+str(p))
if len(uids)!=len(set(uids)):issues.append('duplicate book uid')
if len(chapnos)!=len(set(chapnos)):issues.append('duplicate chapter_no')
qa=list((root/'80_Conversation/TurnFiles').glob('KV-QA-*.md'))
if len(qa)!=22:issues.append('unexpected QA chunks count: '+str(len(qa)))
# Existing snapshots/experiments zipped: CRC check for every ZIP (not Unity compiling).
zip_count=0
for p in (root/'90_Sources').rglob('*.zip'):
 try:
  with zipfile.ZipFile(p) as z:
   if z.testzip() is not None:issues.append('inner ZIP CRC '+str(p))
  zip_count+=1
 except Exception as e:issues.append('inner ZIP invalid '+str(p)+': '+str(e))
report=dict(ok=not issues,issues=issues,source_files=len(rows),chapters=len(chap),sidebar_notes=len(list((root/'02_Sidebars').glob('S-*.md'))),qa_chunks=len(qa),zips_checked=zip_count,unity_test='not_run',obsidian_gui='not_run')
print(json.dumps(report,ensure_ascii=False,indent=2))
sys.exit(0 if not issues else 1)
