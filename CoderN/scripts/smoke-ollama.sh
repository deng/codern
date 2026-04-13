#!/usr/bin/env bash
set -euo pipefail

script_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
repo_root="$(cd "${script_dir}/../.." && pwd)"

model="${1:-qwen3.5:9b}"
host="${OLLAMA_HOST:-http://127.0.0.1:11434}"
workspace="${2:-${repo_root}/CoderN}"

if ! command -v ollama >/dev/null 2>&1; then
  echo "error: ollama is not installed or not on PATH" >&2
  exit 1
fi

if ! curl -fsS "${host%/}/api/tags" >/dev/null; then
  echo "error: Ollama is not reachable at ${host}" >&2
  exit 1
fi

cd "${repo_root}"

dotnet run --project CoderN/CoderN.csproj -- \
  --host "${host}" \
  --model "${model}" \
  --cwd "${workspace}" \
  --approval never \
  --max-steps 2 \
  --ollama-timeout 60 \
  "List the top-level files in this workspace and mention the current branch in one short paragraph."
