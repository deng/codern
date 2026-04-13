using System.Net.Http;
using System.Text;
using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace CoderN;

public sealed class CoderNAgent : IAsyncDisposable
{
    private static readonly HashSet<string> IgnoredPathNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ".git",
        ".mini-coding-agent",
        ".codern",
        "__pycache__",
        ".pytest_cache",
        ".ruff_cache",
        ".venv",
        "venv",
        "bin",
        "obj",
    };

    private readonly CoderNOptions _options;
    private readonly WorkspaceContext _workspace;
    private readonly SessionStore _sessionStore;
    private readonly PersistedSession _persistedSession;
    private readonly HttpClient _httpClient;
    private readonly IApprovalHandler _approvalHandler;
    private ChatClientAgent? _agent;
    private AgentSession? _frameworkSession;
    private readonly ToolCallGuard _toolCallGuard = new();

    private CoderNAgent(
        CoderNOptions options,
        WorkspaceContext workspace,
        SessionStore sessionStore,
        PersistedSession persistedSession,
        HttpClient httpClient,
        IApprovalHandler approvalHandler,
        ChatClientAgent? agent)
    {
        _options = options;
        _workspace = workspace;
        _sessionStore = sessionStore;
        _persistedSession = persistedSession;
        _httpClient = httpClient;
        _approvalHandler = approvalHandler;
        _agent = agent;
    }

    public string SessionPath => _sessionStore.PathFor(_persistedSession.Id);

    public static async Task<CoderNAgent> CreateAsync(CoderNOptions options, CancellationToken cancellationToken = default)
    {
        var workspace = await WorkspaceContext.BuildAsync(options.Cwd, cancellationToken);
        var store = new SessionStore(Path.Combine(workspace.RepoRoot, ".codern", "sessions"));

        var sessionId = options.Resume == "latest" ? store.Latest() : options.Resume;
        PersistedSession persistedSession;
        if (sessionId is null)
        {
            persistedSession = PersistedSession.CreateNew(workspace.RepoRoot);
        }
        else
        {
            try
            {
                persistedSession = await store.LoadAsync(sessionId, cancellationToken);
            }
            catch (FileNotFoundException)
            {
                throw new ArgumentException($"session not found: {sessionId}");
            }
            catch (InvalidDataException)
            {
                throw new ArgumentException($"session is invalid: {sessionId}");
            }
        }

        var httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(options.OllamaTimeoutSeconds),
        };
        var approvalHandler = new ConsoleApprovalHandler();

        // Build tools against the final instance so tool callbacks share the same
        // guard, memory, and history state as AskAsync/ResetAsync.
        var instance = new CoderNAgent(
            options,
            workspace,
            store,
            persistedSession,
            httpClient,
            approvalHandler,
            agent: null);

        var tools = instance.BuildTools();
        var chatClient = new OllamaChatClient(new Uri(options.Host), options.Model, httpClient);
        var agent = chatClient.AsAIAgent(
            new ChatClientAgentOptions
            {
                Id = "codern",
                Name = "CoderN",
                Description = "A local coding agent clone of mini-coding-agent implemented in .NET.",
                ChatOptions = new ChatOptions
                {
                    Temperature = options.Temperature,
                    TopP = options.TopP,
                    MaxOutputTokens = options.MaxOutputTokens,
                    AllowMultipleToolCalls = true,
                    Tools = tools,
                },
                ChatHistoryProvider = new InMemoryChatHistoryProvider(),
                ThrowOnChatHistoryProviderConflict = false,
                WarnOnChatHistoryProviderConflict = false,
                ClearOnChatHistoryProviderConflict = false,
            },
            loggerFactory: null,
            services: null);

        instance._agent = agent;
        await instance.InitializeFrameworkSessionAsync(cancellationToken);
        await instance.SaveAsync(cancellationToken);
        return instance;
    }

    public string BuildWelcome()
    {
        var width = Console.WindowWidth <= 0 ? 80 : Console.WindowWidth;
        return WelcomeBuilder.Build(
            _workspace,
            _options.Model,
            _options.Approval.ToString().ToLowerInvariant(),
            _persistedSession.Id,
            width);
    }

    public string MemoryText() => MemoryFormatter.Format(_persistedSession.Memory);

    public string HistoryText() => HistoryFormatter.Format(_persistedSession.History);

    public async Task<string> AskAsync(string userMessage, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_persistedSession.Memory.Task))
        {
            _persistedSession.Memory.Task = TextUtil.Clip(userMessage.Trim(), 300);
        }

        await InitializeFrameworkSessionAsync(cancellationToken);
        _toolCallGuard.Reset();
        await RecordAsync(new SessionHistoryItem
        {
            Role = "user",
            Content = userMessage,
            CreatedAt = Now(),
        }, cancellationToken);

        var runOptions = new ChatClientAgentRunOptions(new ChatOptions
        {
            Instructions = BuildInstructions(),
            Temperature = _options.Temperature,
            TopP = _options.TopP,
            MaxOutputTokens = _options.MaxOutputTokens,
            AllowMultipleToolCalls = true,
        });

        var response = await Agent().RunAsync(userMessage, _frameworkSession!, runOptions, cancellationToken);
        var final = string.IsNullOrWhiteSpace(response.Text) ? response.ToString() : response.Text;
        final = final.Trim();
        RememberNote(final);
        await RecordAsync(new SessionHistoryItem
        {
            Role = "assistant",
            Content = final,
            CreatedAt = Now(),
        }, cancellationToken);
        return final;
    }

    public async Task ResetAsync(CancellationToken cancellationToken = default)
    {
        _persistedSession.Memory = new SessionMemory();
        _persistedSession.History = [];
        _persistedSession.FrameworkSession = null;
        _frameworkSession = await Agent().CreateSessionAsync(cancellationToken);
        await SaveAsync(cancellationToken);
    }

    public ValueTask DisposeAsync()
    {
        _httpClient.Dispose();
        return ValueTask.CompletedTask;
    }

    private async Task InitializeFrameworkSessionAsync(CancellationToken cancellationToken)
    {
        if (_frameworkSession is not null)
        {
            return;
        }

        if (_persistedSession.FrameworkSession is JsonElement element)
        {
            _frameworkSession = await Agent().DeserializeSessionAsync(element, cancellationToken: cancellationToken);
            return;
        }

        _frameworkSession = await Agent().CreateSessionAsync(cancellationToken);
    }

    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        if (!_options.PersistSession)
        {
            return;
        }

        if (_frameworkSession is not null)
        {
            _persistedSession.FrameworkSession = await Agent().SerializeSessionAsync(_frameworkSession, cancellationToken: cancellationToken);
        }

        await _sessionStore.SaveAsync(_persistedSession, cancellationToken);
    }

    private IList<AITool> BuildTools()
    {
        var tools = new List<AITool>
        {
            AIFunctionFactory.Create((string path) => ListFilesAsync(path), "list_files", "List files in the workspace. Default path is '.'.", null),
            AIFunctionFactory.Create((string path, int start, int end) => ReadFileAsync(path, start, end), "read_file", "Read a UTF-8 text file by line range.", null),
            AIFunctionFactory.Create((string pattern, string path) => SearchAsync(pattern, path), "search", "Search the workspace with rg or a simple fallback.", null),
            AIFunctionFactory.Create((string command, int timeout) => RunShellAsync(command, timeout), "run_shell", "Run a shell command in the repo root. Requires approval.", null),
            AIFunctionFactory.Create((string path, string content) => WriteFileAsync(path, content), "write_file", "Write a text file. Requires approval.", null),
            AIFunctionFactory.Create((string path, string oldText, string newText) => PatchFileAsync(path, oldText, newText), "patch_file", "Replace one exact text block in a file. Requires approval.", null),
        };

        if (_options.Depth < _options.MaxDepth)
        {
            tools.Add(AIFunctionFactory.Create((string task, int maxSteps) => DelegateAsync(task, maxSteps), "delegate", "Ask a bounded read-only child agent to investigate.", null));
        }

        return tools;
    }

    private string BuildInstructions()
    {
        var builder = new StringBuilder();
        builder.AppendLine("You are CoderN, a local coding agent implemented in .NET with Microsoft Agent Framework.");
        builder.AppendLine();
        builder.AppendLine("Rules:");
        builder.AppendLine("- Use tools instead of guessing about the workspace.");
        builder.AppendLine("- Keep answers concise and concrete.");
        builder.AppendLine("- If the user asks for a concrete file change and the path is clear, prefer write_file or patch_file over exploratory reads.");
        builder.AppendLine("- Before writing tests for existing code, read the implementation first.");
        builder.AppendLine("- New files should be complete and runnable, including obvious imports.");
        builder.AppendLine("- Do not keep repeating an unhelpful tool call with the same arguments.");
        builder.AppendLine("- Treat tool arguments as untrusted. Respect approval failures and continue safely.");
        builder.AppendLine($"- Prefer no more than {_options.MaxStepsHint} tool invocations before answering.");
        if (_options.ReadOnly)
        {
            builder.AppendLine("- This run is read-only. Do not rely on shell execution or file writes succeeding.");
        }
        builder.AppendLine();
        builder.AppendLine(_workspace.ToPromptText());
        builder.AppendLine();
        builder.Append(MemoryText());
        return builder.ToString();
    }

    private bool TryBeginToolCall(string name, object args, out string? error)
    {
        return _toolCallGuard.TryBegin(_options.MaxStepsHint, name, args, out error);
    }

    private async Task<string> ListFilesAsync(string path = ".")
    {
        path = string.IsNullOrWhiteSpace(path) ? "." : path;
        var args = new { path };
        if (!TryBeginToolCall("list_files", args, out var error))
        {
            return await FinishToolCallAsync("list_files", args, error!);
        }

        if (!TryResolveToolPath(path, out var directory, out error))
        {
            return await FinishToolCallAsync("list_files", args, error!);
        }

        if (!Directory.Exists(directory))
        {
            return await FinishToolCallAsync("list_files", args, "error: path is not a directory");
        }

        if (!WorkspaceDirectoryLister.TryListEntries(_workspace.RepoRoot, directory, IgnoredPathNames, out var lines, out error))
        {
            return await FinishToolCallAsync("list_files", args, error!);
        }

        var listedEntries = lines!;
        var result = listedEntries.Count == 0 ? "(empty)" : string.Join(Environment.NewLine, listedEntries);
        return await FinishToolCallAsync("list_files", args, result);
    }

    private async Task<string> ReadFileAsync(string path, int start = 1, int end = 200)
    {
        var args = new { path, start, end };
        if (!TryBeginToolCall("read_file", args, out var error))
        {
            return await FinishToolCallAsync("read_file", args, error!);
        }

        if (!TryResolveToolPath(path, out var filePath, out error))
        {
            return await FinishToolCallAsync("read_file", args, error!);
        }

        if (!File.Exists(filePath))
        {
            return await FinishToolCallAsync("read_file", args, "error: path is not a file");
        }

        if (start < 1 || end < start)
        {
            return await FinishToolCallAsync("read_file", args, "error: invalid line range");
        }

        var (lines, readError) = await FileToolIO.TryReadAllLinesAsync(filePath);
        if (readError is not null)
        {
            return await FinishToolCallAsync("read_file", args, readError);
        }

        var body = lines!
            .Skip(start - 1)
            .Take(end - start + 1)
            .Select((line, offset) => $"{start + offset,4}: {line}");

        TrackFile(filePath);
        var result = $"# {Path.GetRelativePath(_workspace.RepoRoot, filePath).Replace('\\', '/')}\n{string.Join(Environment.NewLine, body)}";
        return await FinishToolCallAsync("read_file", args, result);
    }

    private async Task<string> SearchAsync(string pattern, string path = ".")
    {
        var args = new { pattern, path };
        if (string.IsNullOrWhiteSpace(pattern))
        {
            return await FinishToolCallAsync("search", args, "error: pattern must not be empty");
        }

        if (!TryBeginToolCall("search", args, out var error))
        {
            return await FinishToolCallAsync("search", args, error!);
        }

        if (!TryResolveToolPath(string.IsNullOrWhiteSpace(path) ? "." : path, out var target, out error))
        {
            return await FinishToolCallAsync("search", args, error!);
        }

        var resolvedTarget = target!;
        if (await CommandExistsAsync("rg"))
        {
            var rgTarget = Path.GetRelativePath(_workspace.RepoRoot, resolvedTarget).Replace('\\', '/');
            rgTarget = string.IsNullOrEmpty(rgTarget) ? "." : rgTarget;
            var result = await ProcessRunner.RunAsync(
                "rg",
                ["-n", "--smart-case", "--max-count", "200", pattern, rgTarget],
                _workspace.RepoRoot,
                TimeSpan.FromSeconds(20));

            var output = (result.Stdout.Length == 0 ? result.Stderr : result.Stdout).Trim();
            output = output.Length == 0 ? "(no matches)" : output;
            return await FinishToolCallAsync("search", args, output);
        }

        IEnumerable<string> files;
        if (File.Exists(resolvedTarget))
        {
            files = [resolvedTarget];
        }
        else
        {
            var (enumeratedFiles, enumerateError) = FileToolIO.TryEnumerateFiles(resolvedTarget);
            if (enumerateError is not null)
            {
                return await FinishToolCallAsync("search", args, enumerateError);
            }

            files = enumeratedFiles!
                .Where(file => !Path.GetRelativePath(_workspace.RepoRoot, file).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Any(part => IgnoredPathNames.Contains(part)));
        }

        var (joined, fallbackError) = await SearchFallback.FormatMatchesAsync(
            pattern,
            _workspace.RepoRoot,
            files,
            FileToolIO.TryReadAllLinesAsync);
        if (fallbackError is not null)
        {
            return await FinishToolCallAsync("search", args, fallbackError);
        }

        return await FinishToolCallAsync("search", args, joined);
    }

    private async Task<string> RunShellAsync(string command, int timeout = 20)
    {
        var args = new Dictionary<string, object?> { ["command"] = command, ["timeout"] = timeout };
        if (string.IsNullOrWhiteSpace(command))
        {
            return await FinishToolCallAsync("run_shell", args, "error: command must not be empty");
        }

        if (timeout is < 1 or > 120)
        {
            return await FinishToolCallAsync("run_shell", args, "error: timeout must be in [1, 120]");
        }

        if (!TryBeginToolCall("run_shell", args, out var error))
        {
            return await FinishToolCallAsync("run_shell", args, error!);
        }

        if (!await ApproveAsync("run_shell", args))
        {
            return await FinishToolCallAsync("run_shell", args, "error: approval denied for run_shell");
        }

        var (result, shellError) = await ShellToolRunner.TryRunAsync(command, _workspace.RepoRoot, TimeSpan.FromSeconds(timeout));
        if (shellError is not null)
        {
            return await FinishToolCallAsync("run_shell", args, shellError);
        }

        var processResult = result!;
        var output =
            $"exit_code: {processResult.ExitCode}{Environment.NewLine}" +
            $"stdout:{Environment.NewLine}{(string.IsNullOrWhiteSpace(processResult.Stdout) ? "(empty)" : processResult.Stdout.Trim())}{Environment.NewLine}" +
            $"stderr:{Environment.NewLine}{(string.IsNullOrWhiteSpace(processResult.Stderr) ? "(empty)" : processResult.Stderr.Trim())}";

        return await FinishToolCallAsync("run_shell", args, output.Trim());
    }

    private async Task<string> WriteFileAsync(string path, string content)
    {
        var args = new Dictionary<string, object?> { ["path"] = path, ["content"] = content };
        if (string.IsNullOrWhiteSpace(path))
        {
            return await FinishToolCallAsync("write_file", args, "error: missing path");
        }

        if (!TryBeginToolCall("write_file", args, out var error))
        {
            return await FinishToolCallAsync("write_file", args, error!);
        }

        if (!await ApproveAsync("write_file", new Dictionary<string, object?> { ["path"] = path, ["content_length"] = content.Length }))
        {
            return await FinishToolCallAsync("write_file", args, "error: approval denied for write_file");
        }

        if (!TryResolveToolPath(path, out var filePath, out var pathError))
        {
            return await FinishToolCallAsync("write_file", args, pathError!);
        }

        var resolvedFilePath = filePath!;
        var ensureDirectoryError = FileToolIO.TryEnsureParentDirectory(resolvedFilePath);
        if (ensureDirectoryError is not null)
        {
            return await FinishToolCallAsync("write_file", args, ensureDirectoryError);
        }

        var writeError = await FileToolIO.TryWriteAllTextAsync(resolvedFilePath, content);
        if (writeError is not null)
        {
            return await FinishToolCallAsync("write_file", args, writeError);
        }

        TrackFile(resolvedFilePath);
        var result = $"wrote {Path.GetRelativePath(_workspace.RepoRoot, resolvedFilePath).Replace('\\', '/')} ({content.Length} chars)";
        return await FinishToolCallAsync("write_file", args, result);
    }

    private async Task<string> PatchFileAsync(string path, string oldText, string newText)
    {
        var args = new Dictionary<string, object?> { ["path"] = path, ["old_text"] = oldText, ["new_text"] = newText };
        if (string.IsNullOrWhiteSpace(path))
        {
            return await FinishToolCallAsync("patch_file", args, "error: missing path");
        }

        if (string.IsNullOrEmpty(oldText))
        {
            return await FinishToolCallAsync("patch_file", args, "error: old_text must not be empty");
        }

        if (!TryBeginToolCall("patch_file", args, out var error))
        {
            return await FinishToolCallAsync("patch_file", args, error!);
        }

        if (!await ApproveAsync("patch_file", new Dictionary<string, object?> { ["path"] = path }))
        {
            return await FinishToolCallAsync("patch_file", args, "error: approval denied for patch_file");
        }

        if (!TryResolveToolPath(path, out var filePath, out var pathError))
        {
            return await FinishToolCallAsync("patch_file", args, pathError!);
        }

        var resolvedFilePath = filePath!;
        if (!File.Exists(resolvedFilePath))
        {
            return await FinishToolCallAsync("patch_file", args, "error: path is not a file");
        }

        var (text, readError) = await FileToolIO.TryReadAllTextAsync(resolvedFilePath);
        if (readError is not null)
        {
            return await FinishToolCallAsync("patch_file", args, readError);
        }

        var fileText = text!;
        var count = CountOccurrences(fileText, oldText);
        if (count != 1)
        {
            return await FinishToolCallAsync("patch_file", args, $"error: old_text must occur exactly once, found {count}");
        }

        var writeError = await FileToolIO.TryWriteAllTextAsync(resolvedFilePath, fileText.Replace(oldText, newText, StringComparison.Ordinal));
        if (writeError is not null)
        {
            return await FinishToolCallAsync("patch_file", args, writeError);
        }

        TrackFile(resolvedFilePath);
        var result = $"patched {Path.GetRelativePath(_workspace.RepoRoot, resolvedFilePath).Replace('\\', '/')}";
        return await FinishToolCallAsync("patch_file", args, result);
    }

    private async Task<string> DelegateAsync(string task, int maxSteps = 3)
    {
        var args = new { task, maxSteps };
        if (string.IsNullOrWhiteSpace(task))
        {
            return await FinishToolCallAsync("delegate", args, "error: task must not be empty");
        }

        if (!TryBeginToolCall("delegate", args, out var error))
        {
            return await FinishToolCallAsync("delegate", args, error!);
        }

        if (_options.MaxStepsHint <= 0 || maxSteps < 1)
        {
            return await FinishToolCallAsync("delegate", args, "error: invalid delegation step limit");
        }

        if (_options.Depth >= _options.MaxDepth)
        {
            return await FinishToolCallAsync("delegate", args, "error: delegate depth exceeded");
        }

        var childOptions = CreateDelegateOptions(_options, maxSteps);

        await using var child = await CreateAsync(childOptions);
        var result = await child.AskAsync($"Read-only investigation task: {task}");
        var wrapped = $"delegate_result:{Environment.NewLine}{result}";
        return await FinishToolCallAsync("delegate", args, wrapped);
    }

    private async Task<bool> ApproveAsync(string toolName, IReadOnlyDictionary<string, object?> args)
    {
        if (_options.ReadOnly)
        {
            return false;
        }

        if (_options.Approval == ApprovalPolicy.Auto)
        {
            return true;
        }

        if (_options.Approval == ApprovalPolicy.Never)
        {
            return false;
        }

        return await _approvalHandler.RequestApprovalAsync(toolName, args);
    }

    private async Task<string> FinishToolCallAsync(string name, object args, string result)
    {
        RememberNote($"{name}: {TextUtil.Clip(result.Replace(Environment.NewLine, " ", StringComparison.Ordinal), 220)}");
        await RecordAsync(new SessionHistoryItem
        {
            Role = "tool",
            Name = name,
            Args = JsonSerializer.SerializeToElement(args),
            Content = result,
            CreatedAt = Now(),
        }, CancellationToken.None);
        return result;
    }

    private string ResolvePath(string rawPath)
    {
        return WorkspacePathResolver.Resolve(_workspace.RepoRoot, rawPath);
    }

    private bool TryResolveToolPath(string rawPath, out string? resolvedPath, out string? error)
    {
        return WorkspaceToolPath.TryResolve(_workspace.RepoRoot, rawPath, out resolvedPath, out error);
    }

    private void TrackFile(string path)
    {
        Remember(_persistedSession.Memory.Files, MemoryFilePaths.Normalize(_workspace.RepoRoot, path), 8);
    }

    private void RememberNote(string note)
    {
        Remember(_persistedSession.Memory.Notes, TextUtil.Clip(note.Replace("\r", string.Empty).Replace("\n", " ", StringComparison.Ordinal), 220), 5);
    }

    private static void Remember(List<string> bucket, string item, int limit)
    {
        if (string.IsNullOrWhiteSpace(item))
        {
            return;
        }

        bucket.Remove(item);
        bucket.Add(item);
        while (bucket.Count > limit)
        {
            bucket.RemoveAt(0);
        }
    }

    private static int CountOccurrences(string text, string pattern)
    {
        var count = 0;
        var index = 0;
        while ((index = text.IndexOf(pattern, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += pattern.Length;
        }

        return count;
    }

    private async Task<bool> CommandExistsAsync(string command)
    {
        var (result, error) = await ShellToolRunner.TryRunAsync($"command -v {command}", _workspace.RepoRoot, TimeSpan.FromSeconds(5));
        if (error is not null || result is null)
        {
            return false;
        }

        return result.ExitCode == 0 && !string.IsNullOrWhiteSpace(result.Stdout);
    }

    private static string Now() => DateTimeOffset.UtcNow.ToString("O");

    internal static CoderNOptions CreateDelegateOptions(CoderNOptions parent, int maxSteps)
    {
        return new CoderNOptions
        {
            Cwd = parent.Cwd,
            Model = parent.Model,
            Host = parent.Host,
            OllamaTimeoutSeconds = parent.OllamaTimeoutSeconds,
            Approval = ApprovalPolicy.Never,
            MaxStepsHint = Math.Min(maxSteps, Math.Max(1, parent.MaxStepsHint - 1)),
            MaxOutputTokens = parent.MaxOutputTokens,
            Temperature = parent.Temperature,
            TopP = parent.TopP,
            ReadOnly = true,
            PersistSession = false,
            Depth = parent.Depth + 1,
            MaxDepth = parent.MaxDepth,
        };
    }

    private ChatClientAgent Agent() => _agent ?? throw new InvalidOperationException("agent has not been initialized");

    private async Task RecordAsync(SessionHistoryItem item, CancellationToken cancellationToken)
    {
        _persistedSession.History.Add(item);
        await SaveAsync(cancellationToken);
    }
}
