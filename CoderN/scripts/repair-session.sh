#!/usr/bin/env bash
set -euo pipefail

usage() {
  cat <<'EOF'
Usage: repair-session.sh <session-id|latest> [workspace]

Moves one invalid session JSON out of .codern/sessions into
.codern/sessions-invalid with a timestamped backup name.

Examples:
  ./CoderN/scripts/repair-session.sh latest /path/to/workspace
  ./CoderN/scripts/repair-session.sh 20260413-101010-abcdef123456 .
EOF
}

if [[ "${1:-}" == "-h" || "${1:-}" == "--help" ]]; then
  usage
  exit 0
fi

session_arg="${1:-}"
workspace_arg="${2:-.}"

if [[ -z "${session_arg}" ]]; then
  usage >&2
  exit 1
fi

if ! command -v python3 >/dev/null 2>&1; then
  echo "error: python3 is required for session validation" >&2
  exit 1
fi

workspace="$(cd "${workspace_arg}" && pwd -P)"
if repo_root="$(git -C "${workspace}" rev-parse --show-toplevel 2>/dev/null)"; then
  repo_root="$(cd "${repo_root}" && pwd -P)"
else
  repo_root="${workspace}"
fi

sessions_dir="${repo_root}/.codern/sessions"
invalid_dir="${repo_root}/.codern/sessions-invalid"

if [[ ! -d "${sessions_dir}" ]]; then
  echo "error: session directory not found: ${sessions_dir}" >&2
  exit 1
fi

if [[ "${session_arg}" == "latest" ]]; then
  session_path="$(
    python3 - "${sessions_dir}" <<'PY'
import os
import sys

root = sys.argv[1]
files = []
for name in os.listdir(root):
    if not name.endswith(".json"):
        continue
    path = os.path.join(root, name)
    if os.path.isfile(path):
        files.append(path)

if not files:
    sys.exit(1)

files.sort(key=lambda path: (os.path.getmtime(path), os.path.basename(path).lower()))
print(files[-1])
PY
  )" || {
    echo "error: no session files found in ${sessions_dir}" >&2
    exit 1
  }
  session_id="$(basename "${session_path}" .json)"
else
  session_id="${session_arg}"
  session_path="${sessions_dir}/${session_id}.json"
fi

if [[ ! -f "${session_path}" ]]; then
  echo "error: session file not found: ${session_id}" >&2
  exit 1
fi

validation_error="$(
  python3 - "${session_path}" <<'PY'
import json
import sys

path = sys.argv[1]
try:
    with open(path, "r", encoding="utf-8") as handle:
        payload = json.load(handle)
except Exception as exc:
    print(f"{type(exc).__name__}: {exc}")
    sys.exit(1)

if not isinstance(payload, dict):
    print("top-level JSON value must be an object")
    sys.exit(1)

required_keys = ("id", "created_at", "workspace_root", "memory", "history")
for key in required_keys:
    if key not in payload:
        print(f"missing required key: {key}")
        sys.exit(1)
PY
  )" && validation_error="" || true

if [[ -z "${validation_error}" ]]; then
  echo "session is valid: ${session_id}"
  echo "path: ${session_path}"
  exit 0
fi

mkdir -p "${invalid_dir}"
timestamp="$(date -u +%Y%m%dT%H%M%SZ)"
backup_path="${invalid_dir}/${session_id}-${timestamp}.json"
reason_path="${invalid_dir}/${session_id}-${timestamp}.reason.txt"

mv "${session_path}" "${backup_path}"
printf '%s\n' "${validation_error}" > "${reason_path}"

echo "moved invalid session: ${session_id}"
echo "from: ${session_path}"
echo "to:   ${backup_path}"
echo "why:  ${validation_error}"
echo "note: the original file was removed from active sessions; the parse error was saved to ${reason_path}"
