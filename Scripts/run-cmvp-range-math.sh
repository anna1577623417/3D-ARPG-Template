#!/usr/bin/env bash
set -euo pipefail
umask 077
tools=$(cd "$(dirname "$0")" && pwd -P)
rev=7fe2936261d2579fd385d0b2602628ab102c31c2
python3 -B "$tools/check_cmvp_fit.py" "$rev"
mkdir -- "${1:?new output directory}"
out=$(cd "$1" && pwd -P)
m=$(mktemp -d)
trap 'rm -rf -- "$m"' EXIT
git archive "$rev" Assets/Arpg/Core Assets/Arpg/Code Assets/Arpg/Tests Dotnet global.json | tar xf - -C "$m"
cp "$tools"/CmvpFit/{CmvpPlaybackRange,CmvpRangeMathTests}.cs "$m/Dotnet/Tests/"
for name in Punch QuickJab; do
    git show "$rev:Assets/Arpg/Content/Characters/RobotExpressive/SO_$name.asset" > "$m/Dotnet/Tests/SO_$name.asset"
done
cd "$m"
sed -i '/<\/Project>/i\  <ItemGroup><None Update="SO_*.asset" CopyToOutputDirectory="Always" /></ItemGroup>' Dotnet/Tests/Tests.csproj
extra=()
if [[ -n ${CMVP_NUGET_SOURCE:-} ]]; then extra+=(--source "$CMVP_NUGET_SOURCE"); fi
dotnet restore Dotnet/Tests --locked-mode -p:NuGetAudit=false "${extra[@]}"
dotnet test Dotnet/Tests -c Release --no-restore --disable-build-servers --logger 'trx;LogFileName=Range.trx' --results-directory "$out"
