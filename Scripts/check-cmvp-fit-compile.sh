#!/usr/bin/env bash
# Supplemental Linux API check. No Editor invocation, package import or test execution.
set -euo pipefail
u=$(dirname "${UNITY_EDITOR:?set the Unity path}")/Data
f=$u/Resources/PackageManager/BuiltInPackages
m=$(mktemp -d)
trap 'rm -rf -- "$m"' EXIT
git archive 7fe2936261d2579fd385d0b2602628ab102c31c2 Assets/Arpg/Code/Runtime | tar xf - -C "$m"
ref=()
for file in "$u"/NetStandard/compat/2.1.0/shims/netfx/*.dll "$u"/NetStandard/ref/2.1.0/*.dll \
    "$u"/Managed/UnityEngine/{UnityEngine,UnityEditor}*.dll "$f"/com.unity.ext.nunit/net472/unity-custom/nunit.framework.dll; do
    ref+=("-r:$file")
done
sdk=$(dotnet --list-sdks | sed -n 's/^8\.0\.416 \[\(.*\)\]$/\1/p')
csc=(dotnet "$sdk/8.0.416/Roslyn/bincore/csc.dll" -nologo -noconfig -nostdlib -langversion:9 -define:UNITY_EDITOR -target:library)
attr="$f/com.unity.test-framework/UnityEngine.TestRunner/NUnitExtensions/Attributes"
"${csc[@]}" "${ref[@]}" -out:"$m/UnityEngine.TestRunner.dll" "$attr"/{UnityCombinatorialStrategy,UnityTestAttribute}.cs
mapfile -d '' runtime < <(find "$m/Assets" -name '*.cs' -print0)
"${csc[@]}" "${ref[@]}" -out:"$m/Probe.dll" -r:"$m/UnityEngine.TestRunner.dll" "${runtime[@]}" Scripts/CmvpFit/*.cs Scripts/CmvpIdentityTests.cs
echo 'PASS Roslyn compile only'
