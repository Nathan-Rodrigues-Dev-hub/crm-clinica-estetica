#!/usr/bin/env bash
# Recria o ambiente de DEMONSTRAÇÃO do zero: apaga banco e uploads da demo e sobe de novo,
# com os dados fictícios recalculados para a semana atual. NÃO toca na produção.
# Uso (no VPS, dentro de deploy/):  ./demo-reset.sh
set -euo pipefail
cd "$(dirname "$0")"

COMPOSE=(docker compose -f docker-compose.prod.yml -f docker-compose.demo.yml)
PROJETO="${COMPOSE_PROJECT_NAME:-$(basename "$PWD")}"

echo "Parando a demo (produção continua no ar)…"
"${COMPOSE[@]}" rm -sf api-demo db-demo

echo "Apagando banco e uploads da demo…"
docker volume rm -f "${PROJETO}_demo_pgdata" "${PROJETO}_demo_uploads" >/dev/null

echo "Subindo a demo de novo…"
"${COMPOSE[@]}" up -d db-demo api-demo

echo "Pronto. Acompanhe com:  ${COMPOSE[*]} logs -f api-demo"
