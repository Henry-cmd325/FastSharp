#!/usr/bin/env bash
# Publishes Samples/AotSmoke with Native AOT, starts the binary and checks its endpoints.
# Usage: eng/aot-smoke.sh [runtime-identifier]   (default: linux-x64)
set -euo pipefail

rid="${1:-linux-x64}"
root="$(cd "$(dirname "$0")/.." && pwd)"
out="$root/artifacts/aot-smoke"
port="${AOT_SMOKE_PORT:-5199}"
base="http://127.0.0.1:$port"

dotnet publish "$root/Samples/AotSmoke/AotSmoke.csproj" -c Release -r "$rid" -o "$out"

ASPNETCORE_URLS="$base" "$out/AotSmoke" > "$out/run.log" 2>&1 &
pid=$!
trap 'kill $pid 2>/dev/null || true' EXIT

for _ in $(seq 1 50); do
  if curl -fs --noproxy '*' "$base/health" > /dev/null 2>&1; then break; fi
  if ! kill -0 $pid 2>/dev/null; then echo "The app exited during startup:"; cat "$out/run.log"; exit 1; fi
  sleep 0.2
done

failures=0
check() {
  local name="$1" expected_status="$2" expected_body="$3"; shift 3
  local body status
  body="$(curl -s --noproxy '*' -o - -w '\n%{http_code}' "$@")"
  status="${body##*$'\n'}"
  body="${body%$'\n'*}"
  if [[ "$status" == "$expected_status" && "$body" == *"$expected_body"* ]]; then
    echo "PASS $name"
  else
    echo "FAIL $name: expected $expected_status containing '$expected_body', got $status '$body'"
    failures=$((failures + 1))
  fi
}

check "endpoint without group"  200 'ok'                    "$base/health"
check "GET with handler service" 200 '"message":"Hello, Ada!"' "$base/api/greetings/Ada"
check "POST with JSON body"      200 '"message":"Hello, Bob!"' -X POST -H 'Content-Type: application/json' -d '{"name":"Bob"}' "$base/api/greetings"
check "second assembly"         200 'invoices'              "$base/billing/invoices"
check "POST with invalid body"   400 '"Name":["Name is required."]' -X POST -H 'Content-Type: application/json' -d '{"name":""}' "$base/api/greetings"

if (( failures > 0 )); then
  echo "--- app log ---"; cat "$out/run.log"
  exit 1
fi
echo "AOT smoke test passed."
