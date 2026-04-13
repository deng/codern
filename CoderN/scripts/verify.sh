#!/usr/bin/env bash
set -euo pipefail

script_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
repo_root="$(cd "${script_dir}/../.." && pwd)"

cd "${repo_root}"

dotnet restore CoderN.sln -m:1
dotnet build CoderN.sln --no-restore -m:1
dotnet test CoderN.sln --no-build -m:1
