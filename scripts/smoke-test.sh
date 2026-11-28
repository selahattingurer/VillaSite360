#!/usr/bin/env bash
# VillaSite360 API smoke testi
# Kullanım: bash scripts/smoke-test.sh [baseUrl]
set -euo pipefail

BASE="${1:-http://localhost:5080}"
EMAIL="${SMOKE_EMAIL:-admin@villasite360.com}"
PASSWORD="${SMOKE_PASSWORD:-Admin123!}"

echo "==> Login: $EMAIL"
TOKEN=$(curl -s -X POST "$BASE/api/v1/auth/login" \
  -H "Content-Type: application/json" \
  -d "{\"email\":\"$EMAIL\",\"password\":\"$PASSWORD\"}" \
  | node -e "let d='';process.stdin.on('data',c=>d+=c).on('end',()=>{const j=JSON.parse(d);if(!j.accessToken){console.error(d);process.exit(1)}console.log(j.accessToken)})")

AUTH="Authorization: Bearer $TOKEN"
FAIL=0

check() {
  local path="$1"
  local code
  code=$(curl -s -o /dev/null -w "%{http_code}" "$BASE$path" -H "$AUTH")
  if [ "$code" -ge 200 ] && [ "$code" -lt 300 ]; then
    echo "  OK   $code  $path"
  else
    echo "  FAIL $code  $path"
    FAIL=$((FAIL + 1))
  fi
}

echo "==> GET kontrolleri"
for path in \
  /api/v1/dashboard/summary \
  /api/v1/integrations/dashboard-pulse \
  /api/v1/site-map \
  /api/v1/public/sites \
  /api/v1/public/site-branding \
  /api/v1/settings/branding \
  /api/v1/villas?page=1\&pageSize=5 \
  /api/v1/villas/1 \
  /api/v1/owners?page=1\&pageSize=5 \
  /api/v1/tenants?page=1\&pageSize=5 \
  /api/v1/dues?page=1\&pageSize=5 \
  /api/v1/due-definitions \
  /api/v1/collections?page=1\&pageSize=5 \
  /api/v1/incomes?page=1\&pageSize=5 \
  /api/v1/expenses?page=1\&pageSize=5 \
  /api/v1/employees?page=1\&pageSize=5 \
  /api/v1/assets?page=1\&pageSize=5 \
  /api/v1/tickets?page=1\&pageSize=5 \
  /api/v1/announcements?page=1\&pageSize=5 \
  /api/v1/reports/debtors?page=1\&pageSize=5 \
  /api/v1/reports/income-expense \
  /api/v1/settings/roles \
  /api/v1/settings/users \
  /api/v1/settings/permissions \
  /health/ready
do
  check "$path"
done

echo "==> Yetki kontrolü (portal kullanıcısı başka villayı görmemeli)"
OWNER_TOKEN=$(curl -s -X POST "$BASE/api/v1/auth/login" \
  -H "Content-Type: application/json" \
  -d '{"email":"malik@villasite360.com","password":"Malik123!"}' \
  | node -e "let d='';process.stdin.on('data',c=>d+=c).on('end',()=>console.log(JSON.parse(d).accessToken))")

CODE=$(curl -s -o /dev/null -w "%{http_code}" "$BASE/api/v1/villas/5" -H "Authorization: Bearer $OWNER_TOKEN")
if [ "$CODE" = "403" ]; then echo "  OK   403  portal villa izolasyonu"; else echo "  FAIL $CODE  portal villa izolasyonu (403 bekleniyordu)"; FAIL=$((FAIL + 1)); fi

echo
if [ "$FAIL" -gt 0 ]; then echo "Smoke test: $FAIL hata"; exit 1; fi
echo "Smoke test: tüm kontroller başarılı."
