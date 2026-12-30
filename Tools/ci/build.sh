#!/bin/bash
# Runs an editor method. Usage: build.sh <Namespace.Class.Method> [extra Unity arguments]
P="$(cd "$(dirname "$0")/../.." && pwd)"; W="${CR_WORK:-${TMPDIR:-/tmp}/coralrush}"; mkdir -p "$W"
U="${UNITY:-/Applications/Unity/Hub/Editor/6000.3.31f1/Unity.app/Contents/MacOS/Unity}"; L="$W/${1##*.}.log"
"$U" -batchmode -quit -projectPath "$P" -executeMethod "$1" -logFile "$L" "${@:2}"; C=$?; echo "exit $C  log $L"
grep -E "error CS|Shader error|Exception:|BUILD OK|ANDROID BUILD|Missing asset" "$L" | sort -u | head -30; exit $C
