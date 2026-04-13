namespace CoderN;

internal sealed class ConsoleApprovalHandler : IApprovalHandler
{
    public async Task<bool> RequestApprovalAsync(string toolName, IReadOnlyDictionary<string, object?> args, CancellationToken cancellationToken = default)
    {
        Console.Write(ApprovalPrompt.Build(toolName, args));
        var answer = await Task.Run(Console.ReadLine, cancellationToken) ?? string.Empty;
        return ApprovalPrompt.IsApproved(answer);
    }
}
