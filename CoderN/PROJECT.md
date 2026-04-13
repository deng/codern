# What Is CoderN

`CoderN` is a local coding agent implemented in .NET/C#. It is a remake of [`mini-coding-agent`](https://github.com/rasbt/mini-coding-agent.git), but built on top of Microsoft Agent Framework instead of the original single-file Python runtime.

## Project Positioning

`CoderN` is not a generic agent platform and not a cloud product. It is a focused local developer tool with three concrete goals:

- provide the same core coding-agent capability as [`mini-coding-agent`](https://github.com/rasbt/mini-coding-agent.git)
- express that capability in idiomatic .NET and C#
- use Microsoft Agent Framework in its natural execution model instead of re-implementing the Python harness loop verbatim

In practice, this means `CoderN` is meant to be run from a terminal, pointed at a local repository or workspace, and used to inspect files, search code, run approved shell commands, modify files, and persist session state.

## What It Does

At the user-facing level, `CoderN` provides:

- a local REPL CLI and one-shot prompt mode
- workspace context collection from the target repository
- tool-driven file read/search/write/shell workflows
- approval gates for risky tools
- session persistence and resume under `.codern/sessions`
- bounded read-only delegation for investigation tasks
- Ollama as the default local model backend

## Relation To `mini-coding-agent`

`CoderN` exists because [`mini-coding-agent`](https://github.com/rasbt/mini-coding-agent.git) is a good minimal reference implementation of a coding agent:

- it defines a small, practical tool set
- it keeps the runtime understandable
- it has clear safety boundaries around files and shell access
- it is small enough to clone faithfully

`CoderN` follows the same feature intent:

- same general tool surface
- same local-workspace orientation
- same session-oriented workflow
- similar safety model around approval, path boundaries, and read-only delegation

But `CoderN` does not attempt byte-for-byte behavioral compatibility with the Python version. The main deliberate difference is execution ownership: the Python project owns its outer `<tool>/<final>` loop, while `CoderN` lets Microsoft Agent Framework own agent execution and tool-calling flow.

## What It Is Not

`CoderN` is not:

- a production SaaS coding assistant
- a multi-provider orchestration framework
- a fully generic agent SDK
- a line-by-line C# translation of the Python runtime

Those constraints are deliberate. The project is intentionally narrow so the implementation stays inspectable and the behavior stays testable.

## Why Agent Framework

The project uses Microsoft Agent Framework as infrastructure for:

- session handling
- tool integration
- model interaction
- framework-native agent execution

That choice keeps the .NET implementation aligned with the host framework instead of fighting it. When `CoderN` differs from the Python project, the preferred rule is:

- keep feature intent aligned
- keep framework usage idiomatic
- document intentional differences clearly

## Current Maturity

At the current stage, `CoderN` should be understood as a usable aligned implementation, not a throwaway prototype:

- the main coding-agent workflow is implemented
- the major error and boundary paths are covered
- the project includes verification scripts, unit tests, and an opt-in real Ollama integration test

The remaining open items are mostly next-stage enhancements, such as richer non-console hosts or more automated recovery flows, rather than missing core functionality.
