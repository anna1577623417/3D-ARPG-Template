#!/usr/bin/env bash
# Private model inputs never enter the checkout or the evidence folder.
set -euo pipefail
umask 077
[[ $# == 2 ]] || { echo "Usage: bash Scripts/run-cmvp-starter.sh REV NEW_OUTPUT" >&2; exit 2; }
ed=${UNITY_EDITOR:?Specify the absolute path to an activated Editor}
[[ $ed == /* && -x $ed ]] || { echo 'Missing editor' >&2; exit 2; }
tools=$(cd "$(dirname "$0")" && pwd -P)
sha=$(git rev-parse --verify --end-of-options "$1^{commit}")
src=${CMVP_STARTER_DIR:?Specify the private Starter directory}
attacks=${CMVP_PUNCH_DIR:?Specify the UAL Punch directory}
mkdir -- "$2"
o=$(cd "$2" && pwd -P)
m=$(mktemp -d)
trap 'rm -rf -- "$m"' EXIT
p="$m/project"
mkdir "$p" "$m/temp"
export TMPDIR="$m/temp"
git archive "$sha" Assets ProjectSettings Packages | tar xf - -C "$p"
printf '%s\n' "$sha" > "$o/subject.txt"
"$ed" -version > "$o/Version.log"
expected=$(awk '$1=="m_EditorVersion:"{print $2}' "$p/ProjectSettings/ProjectVersion.txt")
[[ "$expected" == 6000.7.0b11 && $(cat "$o/Version.log") == "$expected" ]] || { echo 'Wrong Editor' >&2; exit 1; }
dest="$p/Assets/KvLocalHumanoid"
mkdir "$dest"
for file in "$src"/{Armature,core_main_run_F_01,core_main_run_R_01}.fbx "$attacks"/ANIM_UalPunch{Jab,Cross}.anim; do
    test -s "$file" && test -s "$file.meta" || { echo "Missing asset or meta: ${file##*/}" >&2; exit 2; }
    cp -- "$file" "$file.meta" "$dest/"
done
target="$p/Assets/Arpg/Tests/PlayMode/Animation/CmvpStarterTests.cs"
test ! -e "$target"
cp "$tools/CmvpStarterTests.cs" "$target"
(cd "$dest" && sha256sum -- *) > "$o/inputs.sha256"
(cd "$dest" && awk '$1=="guid:"{print FILENAME, $2}' *.meta) > "$o/inputs.guid"
export CMVP_STARTER_TRACE="$o/Starter.csv"
rc=0
timeout -k 10s 360s "$ed" -batchmode -nographics -projectPath "$p" -logFile "$o/Starter.editor.log" \
    -runTests -testPlatform PlayMode -testFilter Arpg.Tests.Animation.CmvpStarterTests \
    -testResults "$o/Starter.xml" >"$o/Starter.log" 2>&1 || rc=$?
printf 'Starter\t%s\t%s\n' "$rc" "$(date -u +%FT%TZ)" | tee "$o/status.tsv"
if ((rc)); then exit "$rc"; fi
python3 "$tools/verify_cmvp_starter.py" "$o" --sha "$sha"
