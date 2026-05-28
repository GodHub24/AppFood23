#!/usr/bin/env bash
set -euo pipefail

if [[ $# -lt 1 || $# -gt 2 ]]; then
  echo "Usage: $0 /path/to/new-gigachat-credentials.txt [prod|highload]"
  exit 1
fi

NEW_KEY_FILE="$1"
DEPLOY_MODE="${2:-prod}"
if [[ ! -f "${NEW_KEY_FILE}" ]]; then
  echo "File not found: ${NEW_KEY_FILE}"
  exit 1
fi

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
DEPLOY_ROOT="$(cd "${SCRIPT_DIR}/.." && pwd)"
ENV_FILE="${DEPLOY_ROOT}/.env.prod"
TARGET_KEY_FILE="${DEPLOY_ROOT}/secrets/gigachat_api_key.txt"

case "${DEPLOY_MODE}" in
  prod)
    COMPOSE_FILE="${DEPLOY_ROOT}/docker/docker-compose.prod.yml"
    SERVICES=(appfood-api)
    ;;
  highload)
    COMPOSE_FILE="${DEPLOY_ROOT}/docker/docker-compose.highload.yml"
    SERVICES=(appfood-api-1 appfood-api-2 appfood-api-3)
    ;;
  *)
    echo "Unsupported mode '${DEPLOY_MODE}'. Use 'prod' or 'highload'."
    exit 1
    ;;
esac

install -m 600 "${NEW_KEY_FILE}" "${TARGET_KEY_FILE}"
docker compose --env-file "${ENV_FILE}" -f "${COMPOSE_FILE}" up -d --force-recreate "${SERVICES[@]}"

echo "GigaChat credentials rotation completed."
