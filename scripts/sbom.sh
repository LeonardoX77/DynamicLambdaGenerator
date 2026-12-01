#!/usr/bin/env bash
# Local SBOM + vulnerability scan (offline-capable "Xray-like" check).
#   1. Generates a CycloneDX SBOM with the pinned dotnet tool (.config/dotnet-tools.json).
#   2. Scans the SBOM with OSV-Scanner (free, Google; brew install osv-scanner).
# Reports go to ./artifacts/sbom (gitignored).
# Usage: scripts/sbom.sh [--offline]   (--offline reuses OSV DBs downloaded earlier, see docs/SECURITY-SBOM.md)
# Exit code: 0 = no findings, 1 = findings (or scan error), 2 = prerequisite missing.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
OUT="$ROOT/artifacts/sbom"
SBOM="$OUT/bom.cdx.json"
OFFLINE="${1:-}"

export PATH="$HOME/.dotnet:$PATH"
command -v dotnet >/dev/null || { echo "dotnet SDK not found" >&2; exit 2; }
command -v osv-scanner >/dev/null || { echo "osv-scanner not found: brew install osv-scanner" >&2; exit 2; }

mkdir -p "$OUT"
cd "$ROOT"

dotnet tool restore >/dev/null
dotnet CycloneDX DynamicLambdaGenerator.sln -o "$OUT" -fn bom.cdx.json -F Json --exclude-test-projects >/dev/null

COMPONENTS=$(python3 -c 'import json,sys;print(len(json.load(open(sys.argv[1])).get("components",[])))' "$SBOM")
echo "SBOM: $SBOM ($COMPONENTS components)"

SCAN_ARGS=(scan source -L "$SBOM" --format json --output-file "$OUT/osv-report.json")
[[ "$OFFLINE" == "--offline" ]] && SCAN_ARGS+=(--offline-vulnerabilities)

set +e
osv-scanner "${SCAN_ARGS[@]}" >"$OUT/osv-scan.log" 2>&1
RC=$?
set -e
osv-scanner scan source -L "$SBOM" --format table ${OFFLINE:+--offline-vulnerabilities} >"$OUT/osv-report.txt" 2>&1 || true

FINDINGS=$(python3 - "$OUT/osv-report.json" <<'PY'
import json,sys
try: d=json.load(open(sys.argv[1]))
except Exception: print("n/a"); sys.exit()
print(sum(len(p.get("vulnerabilities",[])) for r in d.get("results",[]) for p in r.get("packages",[])))
PY
)
echo "OSV findings: $FINDINGS (reports in $OUT)"
exit $RC
