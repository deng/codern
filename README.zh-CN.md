# AI-Coding 工作区说明

这个工作区当前的核心项目是 `CoderN`，以及它配套的测试工程。

## 主项目

- [CoderN](./CoderN)：基于 .NET / C# 实现的本地 Coding Agent
- [CoderN.Tests](./CoderN.Tests)：`CoderN` 的测试工程
- [CoderN.sln](./CoderN.sln)：solution 文件，用于统一构建和测试

## 建议先看哪些文档

- [CoderN/PROJECT.md](./CoderN/PROJECT.md)：`CoderN` 是什么、为什么存在、以及有意保持的范围
- [CoderN/README.md](./CoderN/README.md)：安装、运行、测试、脚本和差异说明
- [`mini-coding-agent`](https://github.com/rasbt/mini-coding-agent.git)：原始 Python 参考项目

## 基本命令

```bash
dotnet restore CoderN.sln -m:1
dotnet build CoderN.sln --no-restore -m:1
dotnet test CoderN.Tests/CoderN.Tests.csproj -m:1
```

如果需要跑项目自带的验证、Ollama smoke 或 session repair 流程，直接看 [CoderN/scripts](./CoderN/scripts) 下的脚本。
