#!/usr/bin/env bash
# Smoke test for BT03 against a running API on a freshly seeded database.
#   ./scripts/smoke.sh                       # API at http://localhost:5003
#   BASE=http://localhost:5003 REDIS_SERVICE=redis ./scripts/smoke.sh
# REDIS_SERVICE (optional): docker compose service to stop/start for the fallback check.
set -u
BASE=${BASE:-http://localhost:5003}
API=$BASE/api/v1
PASS=0; FAIL=0

check() {  # check "<label>" "<expected>" "<actual>"
  if [[ "$3" == "$2" ]]; then echo "  ok   $1 ($3)"; PASS=$((PASS+1));
  else echo "  FAIL $1: expected '$2', got '$3'"; FAIL=$((FAIL+1)); fi
}
status()  { curl -s -o /dev/null -w '%{http_code}' "$@"; }
xcache()  { curl -s -D - -o /dev/null "$API/courses" | tr -d '\r' | awk -F': ' 'tolower($1)=="x-cache"{print $2}'; }
header()  { tr -d '\r' | awk -F': ' -v h="$1" 'tolower($1)==tolower(h){print $2}'; }
post_reg() { curl -s -o /dev/null -w '%{http_code}' -X POST "$API/courses/$1/registrations" \
               -H 'Content-Type: application/json' -d "{\"memberId\": $2}"; }

echo "1. Cache-aside (X-Cache)"
first=$(xcache); second=$(xcache)
check "GET lan dau" "MISS" "$first"
check "GET thu hai" "HIT" "$second"

echo "2. Invalidation sau khi ghi"
check "POST member 5 vao khoa 4" "201" "$(post_reg 4 5)"
check "GET sau POST" "MISS" "$(xcache)"
check "GET tiep theo" "HIT" "$(xcache)"
reg4=$(curl -s "$API/courses" | grep -o '"id":4,[^}]*' | grep -o '"registered":[0-9]*')
check "So da dang ky khoa 4" '"registered":1' "$reg4"
check "PATCH registration 7 -> cancelled" "200" "$(status -X PATCH "$API/registrations/7" \
      -H 'Content-Type: application/json' -d '{"status":"cancelled"}')"
check "GET sau PATCH" "MISS" "$(xcache)"

echo "3. CORS"
ok_origin=$(curl -s -D - -o /dev/null -X OPTIONS "$API/courses/1/registrations" \
  -H 'Origin: http://localhost:5173' -H 'Access-Control-Request-Method: POST' \
  -H 'Access-Control-Request-Headers: content-type' | header Access-Control-Allow-Origin)
check "Preflight tu http://localhost:5173" "http://localhost:5173" "$ok_origin"
bad_origin=$(curl -s -D - -o /dev/null -X OPTIONS "$API/courses/1/registrations" \
  -H 'Origin: http://evil.example' -H 'Access-Control-Request-Method: POST' | header Access-Control-Allow-Origin)
check "Preflight tu origin la (khong co header)" "" "$bad_origin"

echo "4. Rate limiting (5 lan ghi / 60 giay)"
got429=""
for i in $(seq 1 8); do
  code=$(post_reg 1 5)
  if [[ "$code" == "429" ]]; then got429=$i; break; fi
done
check "Nhan 429 trong vong 8 lan POST" "yes" "$([[ -n $got429 ]] && echo yes || echo no)"
ctype=$(curl -s -D - -o /dev/null -X POST "$API/courses/1/registrations" -H 'Content-Type: application/json' \
  -d '{"memberId":5}' | header Content-Type)
check "429 la Problem Details" "application/problem+json" "$ctype"

if [[ -n "${REDIS_SERVICE:-}" ]]; then
  echo "5. Redis dung -> API van doc CSDL"
  docker compose stop "$REDIS_SERVICE" >/dev/null 2>&1
  check "GET khi Redis dung" "200" "$(status "$API/courses")"
  check "X-Cache khi Redis dung" "MISS" "$(xcache)"
  docker compose start "$REDIS_SERVICE" >/dev/null 2>&1
fi

echo "Ket qua: $PASS ok, $FAIL fail"
[[ $FAIL -eq 0 ]]
