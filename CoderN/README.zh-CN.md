# CoderN

`CoderN` 是 [`mini-coding-agent`](https://github.com/rasbt/mini-coding-agent.git) 的 .NET / C# 复刻版，底层基于 Microsoft Agent Framework。

项目说明：

- [PROJECT.zh-CN.md](./PROJECT.zh-CN.md)：项目是什么、为什么存在、以及有意保持的范围

这份文档只聚焦安装、运行、验证和运维说明。项目定位和范围请先看 [PROJECT.zh-CN.md](./PROJECT.zh-CN.md)。

## 运行要求

- .NET 9 SDK
- 本地可用的 Ollama
- Ollama 中已拉取可用模型

示例：

```bash
ollama serve
ollama pull qwen3.5:9b
```

## 运行方式

交互模式：

```bash
cd CoderN
dotnet run
```

一次性 prompt 模式：

```bash
cd CoderN
dotnet run -- "Inspect this repository and summarize its structure."
```

把 agent 指向本地 checkout 的 `mini-coding-agent`：

```bash
cd CoderN
dotnet run -- --cwd ../mini-coding-agent
```

恢复最近一次 session：

```bash
cd CoderN
dotnet run -- --resume latest
```

从 solution 根目录运行：

```bash
dotnet restore CoderN.sln -m:1
dotnet build CoderN.sln --no-restore -m:1
dotnet test CoderN.sln --no-build -m:1
```

或者直接使用内置验证脚本：

```bash
./CoderN/scripts/verify.sh
```

手动 Ollama smoke 检查：

```bash
./CoderN/scripts/smoke-ollama.sh
```

可选参数：

- 第一个参数：模型名，例如 `qwen3.5:4b`
- 第二个参数：要检查的 workspace 路径
- `OLLAMA_HOST`：覆盖 Ollama base URL

按需启用的 Ollama 自动化集成测试：

```bash
./CoderN/scripts/test-ollama-e2e.sh
```

可选参数：

- 第一个参数：模型名，默认 `qwen3.5:9b`
- `OLLAMA_HOST`：覆盖 Ollama base URL

修复一个损坏的 session 文件：

```bash
./CoderN/scripts/repair-session.sh latest /path/to/workspace
```

可选参数：

- 第一个参数：session id 或 `latest`
- 第二个参数：目标 workspace，默认当前目录

## 主要参数

- `--cwd`：目标 workspace
- `--model`：Ollama 模型名，默认 `qwen3.5:9b`
- `--host`：Ollama 地址，默认 `http://127.0.0.1:11434`
- `--ollama-timeout`：模型请求超时时间，单位秒，默认 `300`
- `--resume`：session id 或 `latest`
- `--approval`：`ask`、`auto`、`never`
- `--max-steps`：传入 instructions 的规划提示
- `--max-output-tokens`：模型输出 token 上限
- `--temperature`：采样温度，默认 `0.2`
- `--top-p`：nucleus sampling 值，默认 `0.9`

## Slash Commands

- `/help`
- `/history`
- `/memory`
- `/session`
- `/reset`
- `/exit`
- `/quit`

## CLI 用法

```text
Usage: codern [--cwd PATH] [--model MODEL] [--host URL] [--ollama-timeout N] [--resume latest|ID] [--approval ask|auto|never] [--max-steps N] [--max-output-tokens N] [--temperature N] [--top-p N] [prompt]
```

使用 `--help` 或 `-h` 输出帮助摘要。  
当 prompt 本身以 `-` 开头时，可用 `--` 结束参数解析。

## 说明

- 项目使用 `Microsoft.Agents.AI` 和 Ollama chat client。
- 工具执行逻辑由 C# 实现，并通过 Agent Framework tools 暴露给模型。
- session 持久化会同时保存 distilled memory 和序列化后的 Agent Framework session state。
- `CoderN` 不复刻 Python 项目的自定义 `<tool>/<final>` 解析循环，agent 执行会有意交给 Microsoft Agent Framework。
- 因此，一些低层运行行为可能与 [`mini-coding-agent`](https://github.com/rasbt/mini-coding-agent.git) 不完全一致，尤其是 malformed-output recovery、retry notices 和精确的 stop-message 语义。
- delegated child 调查是只读且临时的，不会把自己的 session 文件写入 `.codern/sessions`。
- 在当前 macOS/.NET 9 环境下，solution 级的 `dotnet restore/build/test` 在并行 MSBuild 下可能表现不稳定。文档中的 `-m:1` 命令和 `scripts/verify.sh` 是推荐做法。

## 已接受的差异

- agent 执行由 Microsoft Agent Framework 接管，而不是手写 `<tool>/<final>` 外层循环。
- malformed model output recovery 和 retry notices 由框架驱动，不追求与 Python 版逐字一致。
- stop semantics 通过 tool guards 和 framework session flow 控制，而不是依赖原始 Python outer loop。
- tool calling 的批量与顺序可能不同，因为框架运行时启用了 `AllowMultipleToolCalls`。

## 剩余差距

- 现在已经有按需启用的 Ollama 自动化集成测试，但它仍然依赖环境，不属于默认离线或 CI-safe 测试集的一部分。
- session 损坏处理目前是显式而非自动的：损坏 JSON 会明确报 `session is invalid: <id>`，`scripts/repair-session.sh` 可以把坏文件移出活跃 session 目录，但还没有自动的 in-process repair / recovery 流程。
- search 在 `rg` 和 fallback 两条路径上的行为已经基本对齐，包括 smart-case 匹配和稳定的相对路径输出，但某些边角格式仍可能与 Python 实现不同。
- approval prompting 已经走 host-agnostic interface，但默认运行时仍然是 console-based，还没有更丰富的非终端宿主。
