#!/usr/bin/env bash
# Focused, disposable ADS draft -> KV -> observable response trial.
set -euo pipefail
[[ $# == 2 && $2 == /* && ${UNITY_EDITOR:?} == /* ]]
sha=$(git rev-parse --verify --end-of-options "$1^{commit}")
tools=$(cd "$(dirname "$0")" && pwd -P)
out=$2
mkdir "$out"
p=$(mktemp -d)
trap 'rm -rf -- "$p"' EXIT
git archive "$sha" Assets ProjectSettings Packages | tar xf - -C "$p"
printf '%s\n' "$sha" > "$out/subject.txt"
for file in CmvpActionDraft CmvpClipSource CmvpPlaybackRange CmvpResponseTests; do
    dest=Code/Runtime/Presentation/Animation/KV
    if [[ $file == CmvpResponseTests ]]; then dest=Tests/PlayMode/Animation; fi
    path="$p/Assets/Arpg/$dest/$file.cs"
    test ! -e "$path"
    cp "$tools/CmvpFit/$file.cs" "$path"
    sha256sum "$tools/CmvpFit/$file.cs" | sed 's| .*/|  |' >>"$out/scripts.sha256"
done
export CMVP_RESPONSE_TRACE="$out/Response.csv"
rc=0
timeout -k 10s 360s "$UNITY_EDITOR" -batchmode -nographics -projectPath "$p" -logFile "$out/Editor.log" \
    -runTests -testPlatform PlayMode -testFilter Arpg.Tests.Animation.CmvpResponseTests -testResults "$out/Response.xml" || rc=$?
echo "$rc" > "$out/exit.txt"
(( rc == 0 )) || exit "$rc"
python3 - "$out" <<'PY'
import csv,sys,xml.etree.ElementTree as ET
from pathlib import Path
d=Path(sys.argv[1])
cases=ET.parse(d/'Response.xml').findall('.//test-case')
if [(c.get('fullname'),c.get('result')) for c in cases] != [('Arpg.Tests.Animation.CmvpResponseTests.PressDrivesPoseAndFeedback','Passed')]:
    sys.exit('missing or failed response case')
rows=list(csv.DictReader((d/'Response.csv').open(encoding='utf-8-sig')))
a,b=int(rows[1]['active']),int(rows[4]['active'])
if not 0<a<b or [int(r['active']) for r in rows]!=[0,a,a,0,b,b,0]:
    sys.exit('wrong owner')
events=(d/'Response.csv.events').read_text(encoding='utf-8-sig').splitlines()
if events!=[f'{a},Audio.Swing',f'{a},Cancelled',f'{b},Audio.Swing',f'{b},VFX.Trail',f'{b},Completed']:
    sys.exit('wrong feedback')
print('PASS response')
PY
