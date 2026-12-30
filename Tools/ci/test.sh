#!/bin/bash
# Runs tests in a copy-on-write clone, so several can run at once and the project can stay open.
# Usage: test.sh <slot> <EditMode|PlayMode> [test names separated by ;]
P="$(cd "$(dirname "$0")/../.." && pwd)"; W="${CR_WORK:-${TMPDIR:-/tmp}/coralrush}"; C="$W/clone$1"; mkdir -p "$C"
U="${UNITY:-/Applications/Unity/Hub/Editor/6000.3.31f1/Unity.app/Contents/MacOS/Unity}"
[ -d "$C/Library" ] || cp -Rc "$P/Library" "$C/Library"
rm -rf "$C/Assets" "$C/Packages" "$C/ProjectSettings" "$C/Temp"; for d in Assets Packages ProjectSettings; do cp -Rcp "$P/$d" "$C/$d"; done
R="$W/res_$1.xml"; rm -f "$R"; A=(-batchmode); [ "$2" = EditMode ] && A+=(-nographics); [ -n "$3" ] && F=(-testFilter "$3")
"$U" "${A[@]}" -projectPath "$C" -runTests -testPlatform "$2" "${F[@]}" -testResults "$R" -logFile "$W/test_$1.log"; echo "slot $1 $2 exit $?"
grep -E "error CS" "$W/test_$1.log" | sort -u | head; grep -E "^BOT|^GC editor|^ANIM" "$W/test_$1.log"
python3 -I - "$R" <<'PY'
import sys,xml.etree.ElementTree as T
r=T.parse(sys.argv[1]).getroot(); print({k:r.get(k) for k in('total','passed','failed','skipped','duration')})
for c in r.iter('test-case'):
    if c.get('result')!='Passed': print(c.get('result'),c.get('name'),'|',(c.findtext('failure/message') or '')[:600].strip(),'|',(c.findtext('failure/stack-trace') or '')[:300].strip())
PY
