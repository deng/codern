# CoderN 是什么

`CoderN` 是一个基于 .NET / C# 实现的本地 Coding Agent。它以 [`mini-coding-agent`](https://github.com/rasbt/mini-coding-agent.git) 为参考，但底层基于 Microsoft Agent Framework，而不是原始的单文件 Python runtime。

## 项目定位

`CoderN` 不是通用 Agent 平台，也不是云端产品。它是一个聚焦的本地开发工具，目标主要有三点：

- 提供与 [`mini-coding-agent`](https://github.com/rasbt/mini-coding-agent.git) 相同类型的核心 coding-agent 能力
- 用更符合 .NET / C# 习惯的方式表达这些能力
- 在执行模型上采用 Microsoft Agent Framework 的自然用法，而不是逐字复刻 Python 外层 harness loop

这意味着 `CoderN` 主要面向终端使用：指向某个本地仓库或工作区后，可以读取文件、搜索代码、执行经过审批的 shell 命令、修改文件，并把 session 持久化下来。

## 它能做什么

从用户可见的能力看，`CoderN` 目前提供：

- 本地 REPL CLI 和一次性 prompt 模式
- 目标仓库的 workspace context 收集
- 文件读取、搜索、写入、patch 和 shell 工具
- 风险工具审批
- `.codern/sessions` 下的 session 持久化与 resume
- 用于调查任务的有界只读 delegate
- 以 Ollama 作为默认本地模型后端

## 它和 `mini-coding-agent` 的关系

之所以做 `CoderN`，是因为 [`mini-coding-agent`](https://github.com/rasbt/mini-coding-agent.git) 本身就是一个很好的最小 coding agent 参考实现：

- 工具集合小而实用
- runtime 容易理解
- 对文件和 shell 有清晰的安全边界
- 规模足够小，适合做高保真复刻

`CoderN` 继承的是这些功能意图：

- 相近的工具面
- 相近的本地工作区导向
- 相近的 session 驱动工作流
- 相近的审批、路径边界和只读 delegate 安全模型

但 `CoderN` 不追求与 Python 版字节级一致。最关键的有意差异是执行控制权：

- Python 项目自己控制外层 `<tool>/<final>` 循环
- `CoderN` 让 Microsoft Agent Framework 接管 agent 执行和 tool-calling 流程

## 它不是什么

`CoderN` 不是：

- 生产级 SaaS coding assistant
- 多 provider 编排框架
- 通用 Agent SDK
- Python runtime 的逐行 C# 翻译版

这些限制是有意的。项目范围保持收敛，才能让实现足够可读、行为足够可测。

## 为什么使用 Agent Framework

项目把 Microsoft Agent Framework 当作基础设施，主要用于：

- session handling
- tool integration
- model interaction
- framework-native agent execution

这样做的好处是，.NET 实现不需要逆着宿主框架去写。当 `CoderN` 和 Python 版存在差异时，优先原则是：

- 保持功能意图对齐
- 保持框架使用方式自然
- 清楚记录有意保留的差异

## 当前成熟度

就当前阶段而言，`CoderN` 应该被看作“可用的对齐版实现”，而不是一次性原型：

- 主体 coding-agent workflow 已完成
- 主要边界与异常路径已经补齐
- 项目具备验证脚本、单元测试，以及按需启用的真实 Ollama 集成测试

剩余未做的内容，大多属于下一阶段增强，例如更丰富的非 console host 或更自动化的恢复流程，而不是核心功能缺失。
