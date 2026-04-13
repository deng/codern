# AI-Coding Workspace

Chinese overview:

- [README.zh-CN.md](./README.zh-CN.md): 中文项目说明

This workspace currently contains the `CoderN` project and its supporting test project.

## Main Project

- [CoderN](./CoderN): a local coding agent implemented in .NET/C#
- [CoderN.Tests](./CoderN.Tests): test project for `CoderN`
- [CoderN.sln](./CoderN.sln): solution file for build and test

## Where To Read First

- [CoderN/PROJECT.md](./CoderN/PROJECT.md): what `CoderN` is, why it exists, and what scope it keeps
- [CoderN/README.md](./CoderN/README.md): setup, run commands, verification scripts, and behavioral notes
- [`mini-coding-agent`](https://github.com/rasbt/mini-coding-agent.git): original Python reference project

## Basic Commands

```bash
dotnet restore CoderN.sln -m:1
dotnet build CoderN.sln --no-restore -m:1
dotnet test CoderN.Tests/CoderN.Tests.csproj -m:1
```

For project-specific verification, Ollama smoke checks, and session repair helpers, use the scripts under [CoderN/scripts](./CoderN/scripts).
