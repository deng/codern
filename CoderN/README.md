# CoderN

Chinese docs:

- [README.zh-CN.md](./README.zh-CN.md): setup, usage, and behavioral notes in Chinese

`CoderN` is a .NET/C# remake of [`mini-coding-agent`](https://github.com/rasbt/mini-coding-agent.git), built around Microsoft Agent Framework.

Project overview:

- [PROJECT.md](./PROJECT.md): what this project is, why it exists, and what scope it intentionally keeps
- [PROJECT.zh-CN.md](./PROJECT.zh-CN.md): Chinese project overview

This document focuses on setup, runtime usage, verification, and operational notes. For project positioning and scope, read [PROJECT.md](./PROJECT.md) first.

## Requirements

- .NET 9 SDK
- Ollama running locally
- a local model pulled into Ollama

Example:

```bash
ollama serve
ollama pull qwen3.5:9b
```

## Run

Interactive mode:

```bash
cd CoderN
dotnet run
```

One-shot mode:

```bash
cd CoderN
dotnet run -- "Inspect this repository and summarize its structure."
```

Point the agent at a local checkout of `mini-coding-agent`:

```bash
cd CoderN
dotnet run -- --cwd ../mini-coding-agent
```

Resume the latest session:

```bash
cd CoderN
dotnet run -- --resume latest
```

Run from the solution root:

```bash
dotnet restore CoderN.sln -m:1
dotnet build CoderN.sln --no-restore -m:1
dotnet test CoderN.sln --no-build -m:1
```

Or use the bundled verification script:

```bash
./CoderN/scripts/verify.sh
```

Manual Ollama smoke check:

```bash
./CoderN/scripts/smoke-ollama.sh
```

Optional arguments:

- first argument: model name, for example `qwen3.5:4b`
- second argument: workspace path to inspect
- `OLLAMA_HOST`: override the Ollama base URL

Opt-in automated Ollama integration test:

```bash
./CoderN/scripts/test-ollama-e2e.sh
```

Optional arguments:

- first argument: model name, default `qwen3.5:9b`
- `OLLAMA_HOST`: override the Ollama base URL

Repair one invalid session file:

```bash
./CoderN/scripts/repair-session.sh latest /path/to/workspace
```

Optional arguments:

- first argument: session id or `latest`
- second argument: target workspace, default current directory

## Main Flags

- `--cwd`: target workspace
- `--model`: Ollama model name, default `qwen3.5:9b`
- `--host`: Ollama host, default `http://127.0.0.1:11434`
- `--ollama-timeout`: model request timeout in seconds, default `300`
- `--resume`: session id or `latest`
- `--approval`: `ask`, `auto`, `never`
- `--max-steps`: planning hint passed into instructions
- `--max-output-tokens`: model output token cap
- `--temperature`: sampling temperature, default `0.2`
- `--top-p`: nucleus sampling value, default `0.9`

## Slash Commands

- `/help`
- `/history`
- `/memory`
- `/session`
- `/reset`
- `/exit`
- `/quit`

## CLI Usage

```text
Usage: codern [--cwd PATH] [--model MODEL] [--host URL] [--ollama-timeout N] [--resume latest|ID] [--approval ask|auto|never] [--max-steps N] [--max-output-tokens N] [--temperature N] [--top-p N] [prompt]
```

Use `--help` or `-h` to print the usage summary.
Use `--` to stop option parsing when the prompt itself starts with `-`.

## Notes

- This project uses `Microsoft.Agents.AI` plus an Ollama chat client.
- Tool execution is implemented in C# and exposed to the model through Agent Framework tools.
- Session persistence stores both distilled memory and the serialized Agent Framework session state.
- `CoderN` does not reproduce the Python project's custom `<tool>/<final>` parsing loop. Agent execution is intentionally delegated to Microsoft Agent Framework.
- Because of that design choice, some low-level runtime behaviors may differ from [`mini-coding-agent`](https://github.com/rasbt/mini-coding-agent.git), especially malformed-output recovery, retry notices, and exact stop-message semantics.
- Delegated child investigations are read-only and ephemeral; they do not persist their own session files into `.codern/sessions`.
- In the current macOS/.NET 9 environment, solution-level `dotnet restore/build/test` can behave poorly when MSBuild runs in parallel. The documented `-m:1` commands and `scripts/verify.sh` are the supported workaround.

## Accepted Differences

- Agent execution is owned by Microsoft Agent Framework rather than a hand-rolled `<tool>/<final>` loop.
- Malformed model output recovery and retry notices are framework-driven and are not intended to match the Python version byte-for-byte.
- Stop semantics are bounded through tool guards and framework session flow, not through the original Python outer loop.
- Tool calling may batch or sequence differently because `AllowMultipleToolCalls` is enabled through the framework runtime.

## Remaining Gaps

- There is now an opt-in automated Ollama integration test, but it is still environment-dependent and not part of a default offline or CI-safe test run.
- Session corruption handling is now explicit rather than automatic: invalid persisted JSON surfaces as a clear `session is invalid: <id>` error, and `scripts/repair-session.sh` can archive one bad file out of active sessions, but there is still no automatic in-process repair or recovery flow.
- Search behavior is aligned in both the `rg` and fallback paths, including smart-case matching and deterministic relative-path output, but exact edge-case formatting can still differ from the Python implementation.
- Approval prompting now goes through a host-agnostic interface, but the default runtime is still console-based and there is no richer non-terminal host yet.
