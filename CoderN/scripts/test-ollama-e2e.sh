#!/usr/bin/env bash
set -euo pipefail

script_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
repo_root="$(cd "${script_dir}/../.." && pwd)"

model="${1:-qwen3.5:9b}"
host="${OLLAMA_HOST:-http://127.0.0.1:11434}"

if ! curl -fsS "${host%/}/api/tags" >/dev/null; then
  echo "error: Ollama is not reachable at ${host}" >&2
  exit 1
fi

cd "${repo_root}"

CODERN_E2E_OLLAMA_HOST="${host}" \
CODERN_E2E_OLLAMA_MODEL="${model}" \
dotnet test CoderN.Tests/CoderN.Tests.csproj -m:1 --filter "Category=OllamaE2E"
