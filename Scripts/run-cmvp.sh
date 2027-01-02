#!/usr/bin/env bash
# Isolate the tracked subject, run all ordinary suites, then add the probe to that copy only.
set -euo pipefail
umask 077
[[ $# == 2 ]] || { echo 'Usage: UNITY_EDITOR=/path/to/Unity bash Scripts/run-cmvp.sh REV NEW_OUTPUT' >&2; exit 2; }
ed=${UNITY_EDITOR:?Specify an activated Unity executable by absolute path}
[[ $ed == /* && -x $ed ]] || { echo 'Missing editor' >&2; exit 2; }
tools=$(cd "$(dirname "$0")" && pwd -P)
repo=$(git rev-parse --show-toplevel)
sha=$(git -C "$repo" rev-parse --verify --end-of-options "$1^{commit}")
mkdir -- "$2"
o=$(cd "$2" && pwd -P)
m=$(mktemp -d)
trap 'rm -rf -- "$m"' EXIT
p=$m/project
mkdir "$m/temp"
export TMPDIR="$m/temp"
mkdir "$p"
printf '%s\n' "$sha" > "$o/subject.txt"
git -C "$repo" archive "$sha" Assets ProjectSettings Packages Scripts Dotnet global.json .gitignore | tar xf - -C "$p"
cd "$p"
run(){
    local step=$1 rc=0
    shift
    "$@" >"$o/$step.log" 2>&1 || rc=$?
    printf '%s\t%s\t%s\n' "$step" "$rc" "$(date -u +%FT%TZ)" | tee -a "$o/${ledger:-status.tsv}"
    return "$rc"
}
(
    export GIT_DIR="$(git -C "$repo" rev-parse --absolute-git-dir)" GIT_WORK_TREE="$p" GIT_INDEX_FILE="$m/index"
    git read-tree "$sha"
    git ls-tree -rz "$sha" -- Assets ProjectSettings Packages Scripts Dotnet global.json .gitignore |
        python3 -c '
import hashlib, pathlib, sys
for row in sys.stdin.buffer.read().split(b"\0"):
    if not row: continue
    meta, name = row.split(b"\t", 1)
    data = pathlib.Path(name.decode()).read_bytes()
    digest = hashlib.sha1(b"blob %d\0" % len(data) + data).hexdigest()
    if digest != meta.split()[-1].decode():
        sys.exit("Archive drift: " + name.decode())
'
    run Layout python3 Scripts/validate-layout.py
)
run SDK dotnet --version
run Version "$ed" -version
expected=$(awk '$1=="m_EditorVersion:"{print $2}' ProjectSettings/ProjectVersion.txt)
[[ "$expected" == 6000.7.0b11 && "$(cat "$o/Version.log")" == "$expected" ]] || { echo 'Wrong Editor version' >&2; exit 1; }
extra=()
if [[ -n ${CMVP_NUGET_SOURCE:-} ]]; then extra+=(--source "$CMVP_NUGET_SOURCE"); fi
run Restore dotnet restore Dotnet/Tests --locked-mode -p:NuGetAudit=false "${extra[@]}"
run Dotnet dotnet test Dotnet/Tests -c Release --no-restore --disable-build-servers --logger 'trx;LogFileName=Dotnet.trx' --results-directory "$o"
unity(){
    local name=$1
    shift
    run "$name" timeout -k 10s 360s "$ed" -batchmode -nographics -projectPath "$p" -logFile "$o/$name.editor.log" "$@"
}
suite(){
    local name=$1 mode=$2
    shift 2
    unity "$name" -runTests -testPlatform "$mode" -testResults "$o/$name.xml" "$@"
    test -s "$o/$name.xml"
}
unity Compile -quit
suite EditMode EditMode
suite PlayMode PlayMode
contract="$tools/CmvpBaseline.json"
route=$(python3 -c 'import json,sys; print(";".join(json.load(open(sys.argv[1]))["route"]))' "$contract")
suite Route PlayMode -testFilter "$route"
target=Assets/Arpg/Tests/PlayMode/Animation/CmvpScaffoldTests.cs
test ! -e "$target"
cp "$tools/CmvpScaffoldTests.cs" "$target"
export CMVP_PROFILE="$o/Profile.csv" CMVP_TRACE="$o/Trace.csv"
suite Scaffold PlayMode -testFilter Arpg.Tests.Animation.CmvpScaffoldTests
python3 "$tools/verify_cmvp.py" "$o" --sha "$sha" --contract "$contract" --record

# Optional P02 candidate. Only the exported copy receives these types.
if [[ ${CMVP_TIMING:-0} == 1 ]]; then export CMVP_EDIT=1; fi
if [[ ${CMVP_EDIT:-0} == 1 ]]; then export CMVP_AUTHOR=1; fi
if [[ ${CMVP_FIT:-0} == 1 || ${CMVP_AUTHOR:-0} == 1 ]]; then
    fit="$tools/CmvpFit"
    ledger=fit-status.tsv
    export CMVP_RANGE_TRACE="$o/RangeReplay.csv"
    for file in CmvpActionDraft CmvpClipSource CmvpPlaybackRange; do
        target="Assets/Arpg/Code/Runtime/Presentation/Animation/KV/$file.cs"
        test ! -e "$target"
        cp "$fit/$file.cs" "$target"
    done
    for mode in EditMode PlayMode; do
        class="CmvpFit${mode}Tests"
        target="Assets/Arpg/Tests/$mode/Animation/$class.cs"
        test ! -e "$target"
        cp "$fit/$class.cs" "$target"
        suite "Fit$mode" "$mode" -testFilter "Arpg.Tests.Animation.$class"
    done
    cd "$repo"
    python3 -B "$tools/check_cmvp_fit.py" "$sha" --project "$p" --reports "$o" --ranges --summary "$o/RangeSummary.json" | tee "$o/fit-check.log"
fi

if [[ ${CMVP_AUTHOR:-0} == 1 ]]; then
    cd "$p"
    ledger=author-status.tsv
    export CMVP_AUTHOR_TRACE="$o/Author.csv"
    test ! -e Assets/CmvpAuthorProbe
    test ! -e Assets/CmvpAuthorProbe.meta
    export CMVP_AUTHOR_EXPORT=1
    for mode in EditMode PlayMode; do
        class="CmvpAuthor${mode}Tests"
        target="Assets/Arpg/Tests/$mode/Animation/$class.cs"
        test ! -e "$target"
        cp "$fit/$class.cs" "$target"
        suite "Author$mode" "$mode" -testFilter "Arpg.Tests.Animation.$class"
    done
    # Retain the files only in the disposable export until its EXIT trap runs.
    for asset in Source Full Tail; do
        test -s "Assets/CmvpAuthorProbe/$asset.asset"
    done
    cd "$repo"
    python3 -B "$tools/check_cmvp_author.py" "$o" "$sha" | tee "$o/author-check.log"
fi

# Only the throwaway export is mutated. A failure must be the intended assertion.
if [[ ${CMVP_IDENTITY:-0} == 1 ]]; then
    cd "$p"
    ledger=identity-status.tsv
    target=Assets/Arpg/Tests/PlayMode/Animation/CmvpIdentityTests.cs
    test ! -e "$target"
    cp "$tools/CmvpIdentityTests.cs" "$target"
    filter=Arpg.Tests.Animation.CmvpIdentityTests
    suite Identity PlayMode -testFilter "$filter"
    owner=Assets/Arpg/Code/Runtime/Integration/Animation/CharacterActionPlayer.cs
    cp "$owner" "$m/owner"
    python3 - "$owner" <<'PY'
from pathlib import Path
import sys
p = Path(sys.argv[1])
src = p.read_bytes()
guard = b"if (retainPose && _activeId == 0 && !_resumeMovement)"
if src.count(guard) != 1:
    sys.exit("unexpected owner guard")
p.write_bytes(src.replace(guard, b"if (retainPose && !_resumeMovement)"))
PY
    rc=0
    unity OwnerFault -runTests -testPlatform PlayMode -testResults "$o/OwnerFault.xml" \
        -testFilter "$filter.CompletionPreservesSuccessor" || rc=$?
    cp "$m/owner" "$owner"
    git -C "$repo" show "$sha:$owner" | cmp - "$owner"
    suite IdentityRestored PlayMode -testFilter "$filter"
    test "$rc" = 2
    cd "$repo"
    python3 -B "$tools/check_cmvp_identity.py" "$o" "$sha" | tee "$o/identity-check.log"
fi

if [[ ${CMVP_EDIT:-0} == 1 ]]; then
    cd "$p"
    ledger=edit-status.tsv
    export CMVP_PREVIEW="$o/Preview.csv" CMVP_REPLAY="$o/Replay.csv"
    test ! -e Assets/CmvpAuthorProbe/Adjusted.asset
    editor=Assets/Arpg/Tests/EditMode/Animation/CmvpDraftEditor.cs
    test ! -e "$editor"
    cp "$fit/CmvpDraftEditor.cs" "$editor"
    for mode in EditMode PlayMode; do
        class="CmvpEdit${mode}Tests"
        target="Assets/Arpg/Tests/$mode/Animation/$class.cs"
        test ! -e "$target"
        cp "$fit/$class.cs" "$target"
        suite "Draft$mode" "$mode" -testFilter "Arpg.Tests.Animation.$class"
    done
    cd "$repo"
    python3 -B "$tools/check_cmvp_edit.py" "$o" "$sha" | tee "$o/edit-check.log"
fi

if [[ ${CMVP_TIMING:-0} == 1 ]]; then
    cd "$p"
    ledger=timing-status.tsv
    export CMVP_SCRUB="$o/Scrub.csv" CMVP_SEQUENCE="$o/Sequence.csv"
    for mode in EditMode PlayMode; do
        class="CmvpTiming${mode}Tests"
        target="Assets/Arpg/Tests/$mode/Animation/$class.cs"
        test ! -e "$target"
        cp "$fit/$class.cs" "$target"
        suite "Timing$mode" "$mode" -testFilter "Arpg.Tests.Animation.$class"
    done
    cd "$repo"
    python3 -B "$tools/check_cmvp_timing.py" "$o" "$sha" | tee "$o/timing-check.log"
fi
